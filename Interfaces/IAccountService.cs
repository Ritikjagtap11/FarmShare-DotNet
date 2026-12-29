using FarmShare.DTOs;
using System.Threading.Tasks;

namespace FarmShare.Interfaces
{
    public interface IAccountService
    {
        Task<bool> RegisterAsync(RegisterDto registerDto);

        Task<string?> LoginAsync(LoginDto loginDto);
    }
}