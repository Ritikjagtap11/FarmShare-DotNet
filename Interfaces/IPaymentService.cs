using FarmShare.DTOs;

namespace FarmShare.Interfaces{
    public interface IPaymentService{
        Task<CheckoutVm?> GetCheckoutAsync(int bookingId);
        Task<(string OrderId, long AmountPaise,string Currency, string KeyId)>CreateOrderAsync(int bookingId);
        Task<(bool Success, string Message)>VerifyAsync(int bookingId, PaymentVerifyDto dto);
        Task<(bool Success, string Message)>ConfirmCashAsync(int bookingId);
    }
}