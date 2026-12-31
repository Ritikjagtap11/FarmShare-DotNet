using FarmShare.Data;
using FarmShare.DTOs;
using FarmShare.Enums;
using Microsoft.EntityFrameworkCore;

namespace FarmShare.Repositories
{
    public class MarketplaceRepository
    {
        private readonly ApplicationDbContext _context;

        public MarketplaceRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<EquipmentCardVm>> GetLatestAsync(
            int count)
        {
            return await _context.Equipment
                .AsNoTracking()
                .Where(e => e.IsAvailable
                    && e.Provider.IsActive
                    && e.Provider.Role == UserRole.Provider)
                .OrderByDescending(e => e.Id)
                .Take(count)
                .Select(e => new EquipmentCardVm
                {
                    Id = e.Id,
                    Name = e.Name,
                    Category = e.Category,
                    Location = e.Location,
                    PricePerDay = e.PricePerDay,
                    ImageUrl = e.ImageUrl
                })
                .ToListAsync();
        }

        public async Task<List<EquipmentCardVm>> GetAllAsync(
     MarketplaceFilterDto filter)
        {
            var query = _context.Equipment
                .AsNoTracking()
                .Where(e => e.IsAvailable
                    && e.Provider.IsActive
                    && e.Provider.Role == UserRole.Provider);

            // Search by equipment name
            if (!string.IsNullOrWhiteSpace(filter.Name))
            {
                var name = filter.Name.Trim().ToLowerInvariant();

                query = query.Where(e =>
                    e.Name.ToLower().Contains(name));
            }

            // Filter by category
            if (!string.IsNullOrWhiteSpace(filter.Category))
            {
                query = query.Where(e =>
                    e.Category == filter.Category);
            }

            // Search by location
            if (!string.IsNullOrWhiteSpace(filter.Location))
            {
                var location = filter.Location.Trim().ToLowerInvariant();

                query = query.Where(e =>
                    e.Location.ToLower().Contains(location));
            }

            return await query
                .OrderByDescending(e => e.Id)
                .Select(e => new EquipmentCardVm
                {
                    Id = e.Id,
                    Name = e.Name,
                    Category = e.Category,
                    Location = e.Location,
                    PricePerDay = e.PricePerDay,
                    ImageUrl = e.ImageUrl
                })
                .ToListAsync();
        }

        public async Task<EquipmentDetailsVm?> GetDetailsAsync(int id)
        {
            var equipment = await _context.Equipment
                .AsNoTracking()
                .Where(e => e.Id == id
                    && e.IsAvailable
                    && e.Provider.IsActive
                    && e.Provider.Role == UserRole.Provider)
                .Select(e => new EquipmentDetailsVm
                {
                    Id = e.Id,
                    ProviderId = e.ProviderId,
                    ProviderName = e.Provider.Name,
                    Name = e.Name,
                    Category = e.Category,
                    Description = e.Description,
                    PricePerDay = e.PricePerDay,
                    Location = e.Location,
                    ImageUrl = e.ImageUrl,
                    IsAvailable = e.IsAvailable
                })
                .FirstOrDefaultAsync();

            if (equipment == null)
            {
                return null;
            }

            equipment.Reviews = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.Booking.EquipmentId == id)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewItemVm
                {
                    Id = r.Id,
                    FarmerName = r.Booking.Farmer.Name,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            equipment.TotalReviews = equipment.Reviews.Count;

            equipment.AverageRating = equipment.TotalReviews > 0
                ? Math.Round(equipment.Reviews.Average(r => r.Rating), 1)
                : 0;

            return equipment;
        }

    }
}