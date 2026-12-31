using FarmShare.Data;
using FarmShare.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FarmShare.Repositories
{
    public class PaymentRepository
    {
        private readonly ApplicationDbContext _context;

        public PaymentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Booking?> GetBookingByIdAsync(int bookingId)
        {
            return await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Equipment)
                .Include(b => b.Payment)
                .FirstOrDefaultAsync(b => b.Id == bookingId);
        }

        public async Task<Payment?> GetPaymentByBookingIdAsync(int bookingId)
        {
            return await _context.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.BookingId == bookingId);
        }

        public async Task<Payment> AddAsync(Payment payment)
        {
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();
            return payment;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await _context.Database.BeginTransactionAsync();
        }

        public async Task<User?> LockUserAsync(int userId)
        {
            EnsureActiveTransaction();

            var users = await _context.Users
                .FromSqlInterpolated(
                    $"SELECT * FROM `Users` WHERE `Id` = {userId} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync();

            return users.SingleOrDefault();
        }

        public async Task<Equipment?> LockEquipmentAsync(int equipmentId)
        {
            EnsureActiveTransaction();

            var equipment = await _context.Equipment
                .FromSqlInterpolated(
                    $"SELECT * FROM `Equipment` WHERE `Id` = {equipmentId} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync();

            return equipment.SingleOrDefault();
        }

        public async Task<Booking?> LockBookingAsync(int bookingId)
        {
            EnsureActiveTransaction();

            var bookings = await _context.Bookings
                .FromSqlInterpolated(
                    $"SELECT * FROM `Bookings` WHERE `Id` = {bookingId} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync();

            return bookings.SingleOrDefault();
        }

        public async Task<Payment?> LockPaymentAsync(int bookingId)
        {
            EnsureActiveTransaction();

            var payments = await _context.Payments
                .FromSqlInterpolated(
                    $"SELECT * FROM `Payments` WHERE `BookingId` = {bookingId} FOR UPDATE")
                .AsTracking()
                .ToListAsync();

            return payments.SingleOrDefault();
        }

        public void ClearTracking()
        {
            _context.ChangeTracker.Clear();
        }

        private void EnsureActiveTransaction()
        {
            if (_context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException("An active transaction is required.");
            }
        }
    }
}
