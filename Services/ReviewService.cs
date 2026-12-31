using FarmShare.DTOs;
using FarmShare.Enums;
using FarmShare.Interfaces;
using FarmShare.Models;
using FarmShare.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FarmShare.Services
{
    public class ReviewService : IReviewService
    {
        private readonly ReviewRepository _repository;

        public ReviewService(ReviewRepository repository)
        {
            _repository = repository;
        }

        public async Task<(bool Success, string Message, int EquipmentId)>
            CreateAsync(ReviewCreateDto dto, int farmerId)
        {
            var booking = await _repository
                .GetBookingAsync(dto.BookingId, farmerId);

            if (booking == null)
                return (false, "Booking not found.", 0);

            if (booking.Status != BookingStatus.Completed)
                return (false, "Booking is not completed.", 0);

            if (await _repository.ExistsAsync(dto.BookingId))
                return (false, "Review already submitted.", 0);

            if (dto.Rating < 1 || dto.Rating > 5)
                return (false, "Invalid rating.", 0);

            if (string.IsNullOrWhiteSpace(dto.Comment)
                || dto.Comment.Length > 500)
                return (false, "Invalid comment.", 0);

            var review = new Review
            {
                BookingId = dto.BookingId,
                Rating = dto.Rating,
                Comment = dto.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _repository.AddAsync(review);
            }
            catch (DbUpdateException)
            {
                return (false, "Unable to save review.", 0);
            }

            return (true, "Review submitted successfully.",
                booking.EquipmentId);
        }
    }
}