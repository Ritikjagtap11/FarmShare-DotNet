using FarmShare.DTOs;

namespace FarmShare.Interfaces
{
    public interface IMarketplaceService
    {
        Task<List<EquipmentCardVm>>
            GetLatestEquipmentAsync();

        Task<MarketplaceIndexVm> GetMarketplaceAsync(
            MarketplaceFilterDto filter);

        Task<EquipmentDetailsVm?> GetEquipmentDetailsAsync(
            int id);
    }
}