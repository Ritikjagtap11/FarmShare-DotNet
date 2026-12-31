using FarmShare.Data;
using FarmShare.Models;
using Microsoft.EntityFrameworkCore;

namespace FarmShare.Repositories
{
    public class ReviewRepository
    {
        private readonly ApplicationDbContext _context;

        public ReviewRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Booking?> GetBookingAsync(
            int bookingId, int farmerId)
        {
            return await _context.Bookings
                .AsNoTracking()
                .FirstOrDefaultAsync(b =>
                    b.Id == bookingId &&
                    b.FarmerId == farmerId);
        }

        public async Task<bool> ExistsAsync(int bookingId)
        {
            return await _context.Reviews
                .AnyAsync(r => r.BookingId == bookingId);
        }

        public async Task AddAsync(Review review)
        {
            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();
        }
    }
}