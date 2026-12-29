
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmShare.Controllers
{
    [Authorize]
    public class DashboardTestController : Controller
    {
        [Authorize(Roles = "Farmer")]
        public IActionResult Farmer()
        {
            return View();
        }

        [Authorize(Roles = "Provider")]
        public IActionResult Provider()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Admin()
        {
            return View();
        }
    }
}
