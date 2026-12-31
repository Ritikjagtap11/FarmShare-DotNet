using FarmShare.DTOs;

namespace FarmShare.Interfaces
{
    public interface IReviewService
    {
        Task<(bool Success, string Message, int EquipmentId)>
            CreateAsync(ReviewCreateDto dto, int farmerId);
    }
}