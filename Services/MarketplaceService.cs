using FarmShare.DTOs;
using FarmShare.Interfaces;
using FarmShare.Repositories;

namespace FarmShare.Services
{
    public class MarketplaceService : IMarketplaceService
    {
        private readonly MarketplaceRepository _repository;

        public MarketplaceService(
            MarketplaceRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<EquipmentCardVm>>
            GetLatestEquipmentAsync()
        {
            return await _repository.GetLatestAsync(6);
        }

        public async Task<MarketplaceIndexVm> GetMarketplaceAsync(
     MarketplaceFilterDto filter)
        {
            filter.Name = filter.Name?.Trim();
            filter.Location = filter.Location?.Trim();

            var equipment = await _repository.GetAllAsync(filter);

            return new MarketplaceIndexVm
            {
                Filter = filter,
                Equipment = equipment
            };
        }

        public async Task<EquipmentDetailsVm?>
    GetEquipmentDetailsAsync(int id)
        {
            if (id <= 0)
            {
                return null;
            }

            return await _repository.GetDetailsAsync(id);
        }

    }
}