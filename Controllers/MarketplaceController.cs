using FarmShare.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FarmShare.DTOs;

namespace FarmShare.Controllers
{
    public class MarketplaceController : Controller
    {
        private readonly IMarketplaceService
            _marketplaceService;

        public MarketplaceController(
            IMarketplaceService marketplaceService)
        {
            _marketplaceService = marketplaceService;
        }

        [AllowAnonymous]
        [HttpGet("/marketplace")]
        public async Task<IActionResult> Index(
    [FromQuery] MarketplaceFilterDto filter)
        {
            if (!string.IsNullOrEmpty(filter.Category)
                && filter.Category != "Machinery"
                && filter.Category != "Irrigation"
                && filter.Category != "Farming")
            {
                ModelState.AddModelError(
                    nameof(filter.Category),
                    "Invalid equipment category.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var model = await _marketplaceService
                .GetMarketplaceAsync(filter);

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet("/marketplace/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var model = await _marketplaceService
                .GetEquipmentDetailsAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

    }
}