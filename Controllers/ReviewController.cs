using System.Security.Claims;
using FarmShare.DTOs;
using FarmShare.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmShare.Controllers
{
    [Authorize(Roles = "Farmer")]
    public class ReviewController : Controller
    {
        private readonly IReviewService _reviewService;

        public ReviewController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpGet("/review/create/{bookingId:int}")]
        public IActionResult Create(int bookingId)
        {
            return View(new ReviewCreateDto
            {
                BookingId = bookingId
            });
        }

        [HttpPost("/review/create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ReviewCreateDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int farmerId))
                return Forbid();

            var result = await _reviewService
                .CreateAsync(dto, farmerId);

            if (!result.Success)
            {
                ModelState.AddModelError("", result.Message);
                return View(dto);
            }

            TempData["Success"] = result.Message;

            return RedirectToAction(
                "Details",
                "Marketplace",
                new { id = result.EquipmentId });
        }
    }
}