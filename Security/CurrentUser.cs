using FarmShare.Interfaces;
using System.Security.Claims;

namespace FarmShare.Security
{
    public class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor httpContextAccessor;

        public CurrentUser(IHttpContextAccessor httpContextAccessor)
        {
            this.httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? User =>
            httpContextAccessor.HttpContext?.User;

        public int? UserId
        {
            get
            {
                string? id = User?.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                return int.TryParse(id, out int userId)
                    ? userId
                    : null;
            }
        }

        public string? Role =>
            User?.FindFirst(ClaimTypes.Role)?.Value;

        public bool IsAuthenticated =>
            User?.Identity?.IsAuthenticated ?? false;
    }
}