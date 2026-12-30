using FarmShare.DTOs;
using FarmShare.Enums;
using FarmShare.Interfaces;
using FarmShare.Models;
using FarmShare.Repositories;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FarmShare.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly PaymentRepository _repository;
        private readonly ICurrentUser _currentUser;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;

        public PaymentService(PaymentRepository repository, ICurrentUser currentUser,
            IConfiguration configuration, IHttpClientFactory httpClientFactory)
        {
            _repository = repository;
            _currentUser = currentUser;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
        }

        private int GetUserId(UserRole role)
        {
            int? id = _currentUser.UserId;
            if (!_currentUser.IsAuthenticated ||
                !string.Equals(_currentUser.Role, role.ToString(), StringComparison.Ordinal) ||
                !id.HasValue || id.Value <= 0)
            {
                throw new UnauthorizedAccessException("Access denied.");
            }
            return id.Value;
        }

        private (string KeyId, string KeySecret) GetCredentials()
        {
            var key = _configuration["Razorpay:KeyId"];
            var secret = _configuration["Razorpay:KeySecret"];
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(secret) ||
                !key.StartsWith("rzp_test_", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Razorpay test configuration unavailable.");
            }
            return (key, secret);
        }

        private static long ToPaise(decimal amount)
        {
            if (amount <= 0 || amount > 9999999999.99m || decimal.Round(amount, 2) != amount)
            {
                throw new ArgumentException("Invalid payment amount.");
            }
            return checked((long)(amount * 100m));
        }

        private static bool Owns(Booking booking, int providerId, int userId, UserRole role)
        {
            return role == UserRole.Farmer && booking.FarmerId == userId ||
                role == UserRole.Provider && providerId == userId;
        }

        private async Task<Booking> GetOwnedBookingAsync(int bookingId, int userId, UserRole role)
        {
            var booking = await _repository.GetBookingByIdAsync(bookingId);
            if (booking?.Equipment == null ||
                !Owns(booking, booking.Equipment.ProviderId, userId, role))
            {
                throw new KeyNotFoundException("Booking not found.");
            }
            return booking;
        }

        // All writers must use the same lock order: Users, Equipment, Booking, Payment.
        private async Task<(Booking Booking, Payment? Payment)> LockContextAsync(
            Booking snapshot, int userId, UserRole role)
        {
            int farmerId = snapshot.FarmerId;
            int providerId = snapshot.Equipment.ProviderId;
            if (farmerId == providerId)
            {
                throw new InvalidOperationException("Invalid booking participants.");
            }
            foreach (int id in new[] { farmerId, providerId }.OrderBy(id => id))
            {
                var user = await _repository.LockUserAsync(id);
                var expectedRole = id == farmerId ? UserRole.Farmer : UserRole.Provider;
                if (user == null || !user.IsActive || user.Role != expectedRole)
                {
                    throw new UnauthorizedAccessException("Inactive or invalid participant.");
                }
            }
            var equipment = await _repository.LockEquipmentAsync(snapshot.EquipmentId);
            var booking = await _repository.LockBookingAsync(snapshot.Id);
            if (equipment == null || booking == null ||
                booking.EquipmentId != snapshot.EquipmentId ||
                booking.FarmerId != farmerId || equipment.ProviderId != providerId ||
                !Owns(booking, equipment.ProviderId, userId, role))
            {
                throw new KeyNotFoundException("Booking not found or changed.");
            }
            return (booking, await _repository.LockPaymentAsync(booking.Id));
        }

        public async Task<CheckoutVm?> GetCheckoutAsync(int bookingId)
        {
            try
            {
                var booking = await GetOwnedBookingAsync(
                    bookingId, GetUserId(UserRole.Farmer), UserRole.Farmer);
                if (booking.Status != BookingStatus.Accepted)
                {
                    throw new InvalidOperationException("Booking is not accepted.");
                }
                return new CheckoutVm
                {
                    BookingId = booking.Id,
                    Amount = booking.TotalAmount,
                    PaymentStatus = booking.Payment?.Status,
                    RazorpayKeyId = booking.Payment?.Status == PaymentStatus.Paid
                        ? string.Empty : GetCredentials().KeyId
                };
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }

        public async Task<(bool Success, string Message)> ConfirmCashAsync(int bookingId)
        {
            int providerId = GetUserId(UserRole.Provider);
            var snapshot = await GetOwnedBookingAsync(bookingId, providerId, UserRole.Provider);
            await using var transaction = await _repository.BeginTransactionAsync();
            var (booking, payment) = await LockContextAsync(snapshot, providerId, UserRole.Provider);

            if (payment != null && payment.Amount != booking.TotalAmount)
            {
                return (false, "Payment amount mismatch.");
            }
            if (payment?.Status == PaymentStatus.Paid)
            {
                return payment.Method == PaymentMethod.Cash
                    ? (true, "Cash already confirmed.") : (false, "Already paid online.");
            }
            if (booking.Status != BookingStatus.Accepted)
            {
                return (false, "Booking must be accepted first.");
            }
            if (payment != null && (payment.Method == PaymentMethod.Online ||
                payment.RazorpayOrderId != null || payment.RazorpayPaymentId != null))
            {
                return (false, "An online payment record exists.");
            }

            _ = ToPaise(booking.TotalAmount);
            if (payment == null)
            {
                await _repository.AddAsync(new Payment
                {
                    BookingId = bookingId,
                    Amount = booking.TotalAmount,
                    Method = PaymentMethod.Cash,
                    Status = PaymentStatus.Paid,
                    PaidAt = DateTime.UtcNow
                });
            }
            else
            {
                payment.Status = PaymentStatus.Paid;
                payment.PaidAt = DateTime.UtcNow;
                await _repository.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return (true, "Cash payment confirmed successfully.");
        }

        private async Task<JsonElement> GatewayAsync(HttpMethod method, string path, object? body = null)
        {
            var (key, secret) = GetCredentials();
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            using var request = new HttpRequestMessage(method, $"https://api.razorpay.com/v1/{path}");
            var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{key}:{secret}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (body != null)
            {
                request.Content = JsonContent.Create(body);
            }
            try
            {
                using var response = await client.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException("Razorpay API request failed.");
                }
                using var stream = await response.Content.ReadAsStreamAsync();
                using var document = await JsonDocument.ParseAsync(stream);
                return document.RootElement.Clone();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                throw new InvalidOperationException("Razorpay request could not be completed.", ex);
            }
        }

        private static string? Text(JsonElement json, string name)
        {
            return json.ValueKind == JsonValueKind.Object &&
                json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() : null;
        }

        private static long? Number(JsonElement json, string name)
        {
            return json.ValueKind == JsonValueKind.Object &&
                json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
                value.TryGetInt64(out long number) ? number : null;
        }

        private static string Receipt(int bookingId) => $"farmshare-booking-{bookingId}";

        private static bool MatchesOrder(JsonElement order, string orderId, long paise, int bookingId)
        {
            return Text(order, "id") == orderId && Number(order, "amount") == paise &&
                Text(order, "currency") == "INR" && Text(order, "receipt") == Receipt(bookingId);
        }

        // Commit a local reservation before creating an external order.
        // If creation has an uncertain outcome, keep the record for manual reconciliation.
        private async Task<(string? OrderId, long AmountPaise)> ReserveOrderAsync(int bookingId, int farmerId)
        {
            var snapshot = await GetOwnedBookingAsync(bookingId, farmerId, UserRole.Farmer);
            await using var transaction = await _repository.BeginTransactionAsync();
            var (booking, payment) = await LockContextAsync(snapshot, farmerId, UserRole.Farmer);

            if (booking.Status != BookingStatus.Accepted)
            {
                throw new InvalidOperationException("Booking is not accepted.");
            }
            long paise = ToPaise(booking.TotalAmount);
            if (payment != null)
            {
                if (payment.Method != PaymentMethod.Online || payment.Status == PaymentStatus.Paid ||
                    payment.Amount != booking.TotalAmount || payment.RazorpayPaymentId != null)
                {
                    throw new InvalidOperationException("Invalid payment state.");
                }
                if (string.IsNullOrWhiteSpace(payment.RazorpayOrderId))
                {
                    throw new InvalidOperationException("Existing order requires reconciliation.");
                }
                if (payment.Status == PaymentStatus.Failed)
                {
                    payment.Status = PaymentStatus.Pending;
                    await _repository.SaveChangesAsync();
                }
                await transaction.CommitAsync();
                return (payment.RazorpayOrderId, paise);
            }
            await _repository.AddAsync(new Payment
            {
                BookingId = bookingId,
                Amount = booking.TotalAmount,
                Method = PaymentMethod.Online,
                Status = PaymentStatus.Pending
            });
            await transaction.CommitAsync();
            return (null, paise);
        }

        public async Task<(string OrderId, long AmountPaise, string Currency, string KeyId)>
            CreateOrderAsync(int bookingId)
        {
            int farmerId = GetUserId(UserRole.Farmer);
            string keyId = GetCredentials().KeyId;
            var (existingId, paise) = await ReserveOrderAsync(bookingId, farmerId);
            JsonElement order = existingId != null
                ? await GatewayAsync(HttpMethod.Get, $"orders/{Uri.EscapeDataString(existingId)}")
                : await GatewayAsync(HttpMethod.Post, "orders", new
                {
                    amount = paise,
                    currency = "INR",
                    receipt = Receipt(bookingId)
                });

            string? orderId = Text(order, "id");
            if (string.IsNullOrWhiteSpace(orderId) || orderId.Length > 100 ||
                (existingId != null && existingId != orderId) ||
                !MatchesOrder(order, orderId, paise, bookingId) ||
                Text(order, "status") is not ("created" or "attempted"))
            {
                throw new InvalidOperationException("Order requires reconciliation.");
            }
            if (existingId != null)
            {
                return (orderId, paise, "INR", keyId);
            }

            // Reload the reservation in a fresh transaction after the gateway call.
            _repository.ClearTracking();
            var snapshot = await GetOwnedBookingAsync(bookingId, farmerId, UserRole.Farmer);
            await using var transaction = await _repository.BeginTransactionAsync();
            var (booking, payment) = await LockContextAsync(snapshot, farmerId, UserRole.Farmer);
            if (booking.Status != BookingStatus.Accepted || payment == null ||
                payment.Method != PaymentMethod.Online || payment.Status != PaymentStatus.Pending ||
                payment.Amount != booking.TotalAmount || ToPaise(payment.Amount) != paise ||
                payment.RazorpayOrderId != null)
            {
                throw new InvalidOperationException("Payment state changed. Reconciliation required.");
            }
            payment.RazorpayOrderId = orderId;
            await _repository.SaveChangesAsync();
            await transaction.CommitAsync();
            return (orderId, paise, "INR", keyId);
        }

        private static bool ValidSignature(string orderId, PaymentVerifyDto dto, string secret)
        {
            if (dto.RazorpayOrderId != orderId || string.IsNullOrWhiteSpace(dto.RazorpayPaymentId) ||
                dto.RazorpayPaymentId.Length > 100 ||
                dto.RazorpaySignature == null || dto.RazorpaySignature.Length != 64)
            {
                return false;
            }
            byte[] expected = HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes($"{orderId}|{dto.RazorpayPaymentId}"));
            try
            {
                return CryptographicOperations.FixedTimeEquals(expected,
                    Convert.FromHexString(dto.RazorpaySignature));
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public async Task<(bool Success, string Message)> VerifyAsync(int bookingId, PaymentVerifyDto dto)
        {
            int farmerId = GetUserId(UserRole.Farmer);
            var snapshot = await GetOwnedBookingAsync(bookingId, farmerId, UserRole.Farmer);
            var existing = snapshot.Payment;
            if (dto == null || existing == null || existing.Method != PaymentMethod.Online ||
                existing.Amount != snapshot.TotalAmount || string.IsNullOrWhiteSpace(existing.RazorpayOrderId))
            {
                return (false, "Invalid payment record.");
            }

            string orderId = existing.RazorpayOrderId;
            if (!ValidSignature(orderId, dto, GetCredentials().KeySecret))
            {
                return (false, "Invalid signature.");
            }
            if (existing.Status == PaymentStatus.Paid)
            {
                return existing.RazorpayPaymentId == dto.RazorpayPaymentId
                    ? (true, "Payment already verified.") : (false, "Payment ID mismatch.");
            }
            if (snapshot.Status != BookingStatus.Accepted)
            {
                return (false, "Invalid booking status.");
            }

            var gatewayPayment = await GatewayAsync(HttpMethod.Get,
                $"payments/{Uri.EscapeDataString(dto.RazorpayPaymentId)}");
            var gatewayOrder = await GatewayAsync(HttpMethod.Get,
                $"orders/{Uri.EscapeDataString(orderId)}");
            long paise = ToPaise(snapshot.TotalAmount);

            if (Text(gatewayPayment, "id") != dto.RazorpayPaymentId ||
                Text(gatewayPayment, "order_id") != orderId ||
                Text(gatewayPayment, "status") != "captured" ||
                !gatewayPayment.TryGetProperty("captured", out var captured) ||
                captured.ValueKind != JsonValueKind.True ||
                Number(gatewayPayment, "amount") != paise ||
                Text(gatewayPayment, "currency") != "INR" ||
                Number(gatewayPayment, "amount_refunded") != 0 ||
                !MatchesOrder(gatewayOrder, orderId, paise, bookingId) ||
                Text(gatewayOrder, "status") != "paid" ||
                Number(gatewayOrder, "amount_paid") != paise)
            {
                return (false, "Gateway payment verification failed.");
            }

            await using var transaction = await _repository.BeginTransactionAsync();
            var (booking, payment) = await LockContextAsync(snapshot, farmerId, UserRole.Farmer);
            if (payment == null || payment.Method != PaymentMethod.Online ||
                payment.RazorpayOrderId != orderId || payment.Amount != snapshot.TotalAmount ||
                booking.TotalAmount != snapshot.TotalAmount)
            {
                return (false, "Payment information changed.");
            }

            if (payment.Status == PaymentStatus.Paid)
            {
                return payment.RazorpayPaymentId == dto.RazorpayPaymentId
                    ? (true, "Payment already verified.") : (false, "Payment ID mismatch.");
            }
            if (booking.Status != BookingStatus.Accepted || payment.Status != PaymentStatus.Pending ||
                (payment.RazorpayPaymentId != null && payment.RazorpayPaymentId != dto.RazorpayPaymentId))
            {
                return (false, "Invalid payment state.");
            }

            payment.RazorpayPaymentId = dto.RazorpayPaymentId;
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = DateTime.UtcNow;
            await _repository.SaveChangesAsync();
            await transaction.CommitAsync();
            return (true, "Payment verified successfully.");
        }
    }
}
