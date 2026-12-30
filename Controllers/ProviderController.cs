using FarmShare.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmShare.Controllers{
    [Authorize(Roles = "Provider")]
    [Route("provider")]
    public class ProviderController : Controller{
        private readonly IEquipmentService _equipmentService;

        public ProviderController(IEquipmentService equipmentService){
            _equipmentService = equipmentService;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard(){
            try{
                var dashboard = await _equipmentService
                    .GetMyDashboardAsync();

                return View(dashboard);
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
        }
    }
}