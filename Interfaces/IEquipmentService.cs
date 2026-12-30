using FarmShare.DTOs;
using FarmShare.Models;

namespace FarmShare.Interfaces
{
    public interface IEquipmentService{
        Task<List<Equipment>> GetMyEquipmentAsync();
        Task<Equipment?> GetMyEquipmentByIdAsync(int id);
        Task<Equipment> CreateAsync(EquipmentFormDto dto);
        Task<bool> UpdateAsync(int id, EquipmentFormDto dto);
        Task<bool> DeleteAsync(int id);
        Task<ProviderDashboardVm> GetMyDashboardAsync();
    }
}
