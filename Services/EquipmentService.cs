using FarmShare.DTOs;
using FarmShare.Enums;
using FarmShare.Interfaces;
using FarmShare.Models;
using FarmShare.Repositories;

namespace FarmShare.Services
{
    public class EquipmentService : IEquipmentService
    {
        private readonly EquipmentRepository _repository;
        private readonly ICurrentUser _currentUser;
        private readonly ICloudinaryService _cloudinary;
        private readonly ILogger<EquipmentService> _logger;

        public EquipmentService(EquipmentRepository repository,
            ICurrentUser currentUser, ICloudinaryService cloudinary,
            ILogger<EquipmentService> logger)
        {
            _repository = repository;
            _currentUser = currentUser;
            _cloudinary = cloudinary;
            _logger = logger;
        }

        private int GetProviderId()
        {
            int? id = _currentUser.UserId;

            if (!_currentUser.IsAuthenticated || !id.HasValue ||
                id.Value <= 0 ||
                _currentUser.Role != UserRole.Provider.ToString())
            {
                throw new UnauthorizedAccessException("Provider login required.");
            }

            return id.Value;
        }

        private static void ValidateEquipment(EquipmentFormDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length > 100)
                throw new ArgumentException("Invalid equipment name.");

            string[] categories = {
                "Tractor",
                "Harvesting",
                "Irrigation",
                "Tillage",
                "Sowing",
                "Spraying",
                "Other",
                "Machinery",
                "Farming"
            };

            if (!categories.Contains(dto.Category))
                throw new ArgumentException("Invalid equipment category.");

            if (string.IsNullOrWhiteSpace(dto.Description) ||
                dto.Description.Length > 1000)
                throw new ArgumentException("Invalid equipment description.");

            if (dto.PricePerDay <= 0 || dto.PricePerDay > 9999999999.99m ||
                decimal.Round(dto.PricePerDay, 2) != dto.PricePerDay)
                throw new ArgumentException("Invalid price per day.");

            if (string.IsNullOrWhiteSpace(dto.Location) || dto.Location.Length > 100)
                throw new ArgumentException("Invalid equipment location.");
        }

        private static void ApplyEquipmentDetails(Equipment equipment,
            EquipmentFormDto dto)
        {
            equipment.Name = dto.Name.Trim();
            equipment.Category = dto.Category;
            equipment.Description = dto.Description.Trim();
            equipment.PricePerDay = dto.PricePerDay;
            equipment.Location = dto.Location.Trim();
            equipment.IsAvailable = dto.IsAvailable;
        }

        private async Task<Equipment?> GetOwnedEquipmentAsync(int id, int providerId)
        {
            var equipment = await _repository.GetByIdAsync(id);
            return equipment?.ProviderId == providerId ? equipment : null;
        }

        private async Task<Equipment?> GetLockedOwnedEquipmentAsync(int id, int providerId)
        {
            var equipment = await _repository.LockEquipmentForUpdateAsync(id);
            return equipment?.ProviderId == providerId ? equipment : null;
        }

        private async Task EnsureActiveProviderAsync(int providerId)
        {
            var provider = await _repository.LockProviderAsync(providerId);

            if (provider == null || !provider.IsActive ||
                provider.Role != UserRole.Provider)
            {
                throw new UnauthorizedAccessException("Invalid or inactive provider.");
            }
        }

        private async Task EnsureEquipmentCanBeDisabledAsync(int id)
        {
            if (await _repository.HasActiveOrAcceptedBookingsAsync(id))
            {
                throw new InvalidOperationException(
                    "Equipment has an accepted or active booking.");
            }
        }

        private async Task DeleteImageAsync(string? publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
                return;

            try
            {
                if (!await _cloudinary.DeleteImageAsync(publicId))
                    _logger.LogWarning("Image cleanup failed: {PublicId}", publicId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Image cleanup failed: {PublicId}", publicId);
            }
        }

        // Provider Dashboard
        public Task<ProviderDashboardVm> GetMyDashboardAsync()
        {
            return _repository.GetProviderDashboardAsync(GetProviderId());
        }

        // Get All Equipment
        public Task<List<Equipment>> GetMyEquipmentAsync()
        {
            return _repository.GetByProviderIdAsync(GetProviderId());
        }

        // Get Equipment By ID
        public Task<Equipment?> GetMyEquipmentByIdAsync(int id)
        {
            return GetOwnedEquipmentAsync(id, GetProviderId());
        }

        // Create Equipment
        public async Task<Equipment> CreateAsync(EquipmentFormDto dto)
        {
            int providerId = GetProviderId();
            ValidateEquipment(dto);

            var image = dto.Image == null ? null :
                await _cloudinary.UploadImageAsync(dto.Image);

            bool commitStarted = false;

            try
            {
                await using var transaction =
                    await _repository.BeginTransactionAsync();

                await EnsureActiveProviderAsync(providerId);

                var equipment = new Equipment
                {
                    ProviderId = providerId,
                    ImageUrl = image?.Url,
                    ImagePublicId = image?.PublicId
                };

                ApplyEquipmentDetails(equipment, dto);

                var saved = await _repository.AddAsync(equipment);

                commitStarted = true;
                await transaction.CommitAsync();

                return saved;
            }
            catch
            {
                if (!commitStarted)
                    await DeleteImageAsync(image?.PublicId);
                else if (image != null)
                    _logger.LogWarning("Check database before deleting image {PublicId}", image.PublicId);

                throw;
            }
        }

        // Update Equipment
        public async Task<bool> UpdateAsync(int id, EquipmentFormDto dto)
        {
            int providerId = GetProviderId();
            ValidateEquipment(dto);

            var existing = await GetOwnedEquipmentAsync(id, providerId);

            if (existing == null)
                return false;

            var image = dto.Image == null ? null :
                await _cloudinary.UploadImageAsync(dto.Image);

            string? oldImageId = null;
            bool commitStarted = false;
            bool saved = false;

            try
            {
                await using var transaction =
                    await _repository.BeginTransactionAsync();

                await EnsureActiveProviderAsync(providerId);

                var equipment = await GetLockedOwnedEquipmentAsync(id, providerId);

                if (equipment != null)
                {
                    if (equipment.IsAvailable && !dto.IsAvailable)
                        await EnsureEquipmentCanBeDisabledAsync(id);

                    if (image != null)
                    {
                        if (equipment.ImagePublicId != image.PublicId)
                            oldImageId = equipment.ImagePublicId;

                        equipment.ImageUrl = image.Url;
                        equipment.ImagePublicId = image.PublicId;
                    }

                    ApplyEquipmentDetails(equipment, dto);

                    await _repository.SaveChangesAsync();

                    commitStarted = true;
                    await transaction.CommitAsync();

                    saved = true;
                }
            }
            catch
            {
                if (!commitStarted && image?.PublicId != existing.ImagePublicId)
                    await DeleteImageAsync(image?.PublicId);
                else if (commitStarted && image != null)
                    _logger.LogWarning("Check database before deleting image {PublicId}", image.PublicId);

                throw;
            }

            if (saved)
                await DeleteImageAsync(oldImageId);
            else if (image?.PublicId != existing.ImagePublicId)
                await DeleteImageAsync(image?.PublicId);

            return saved;
        }

        // Delete Equipment
        public async Task<bool> DeleteAsync(int id)
        {
            int providerId = GetProviderId();
            string? imageId = null;

            await using (var transaction = await _repository.BeginTransactionAsync())
            {
                await EnsureActiveProviderAsync(providerId);

                var equipment = await GetLockedOwnedEquipmentAsync(id, providerId);

                if (equipment == null)
                    return false;

                await EnsureEquipmentCanBeDisabledAsync(id);

                if (await _repository.HasBookingHistoryAsync(id))
                {
                    equipment.IsAvailable = false;
                    await _repository.SaveChangesAsync();
                }
                else
                {
                    imageId = equipment.ImagePublicId;
                    await _repository.DeleteAsync(equipment);
                }

                await transaction.CommitAsync();
            }

            await DeleteImageAsync(imageId);

            return true;
        }
    }
}