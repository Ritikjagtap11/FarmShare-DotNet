using FarmShare.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FarmShare.DTOs;

namespace FarmShare.Controllers
{
    [Authorize(Roles = "Provider")]
    [Route("provider/equipment")]
    public class EquipmentController : Controller{
        private readonly IEquipmentService _equipmentService;

        public EquipmentController(IEquipmentService equipmentService){
            _equipmentService = equipmentService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(){
            var equipment = await _equipmentService
                .GetMyEquipmentAsync();

            return View(equipment);
        }

        [HttpGet("create")]
        public IActionResult Create(){
            return View(new EquipmentFormDto());
        }

        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EquipmentFormDto dto){
            if (!ModelState.IsValid)
            {
                return View(dto);
            }

            try
            {
                await _equipmentService.CreateAsync(dto);

                TempData["SuccessMessage"] =
                    "Equipment added successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please check the equipment details and image.");

                return View(dto);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpGet("{id:int}/edit")]
        public async Task<IActionResult> Edit(int id){
            try{
                var equipment = await _equipmentService
                    .GetMyEquipmentByIdAsync(id);

                if (equipment == null){
                    return NotFound();
                }

                var dto = new EquipmentFormDto{
                    Name = equipment.Name,
                    Category = equipment.Category,
                    Description = equipment.Description,
                    PricePerDay = equipment.PricePerDay,
                    Location = equipment.Location,
                    IsAvailable = equipment.IsAvailable
                };

                return View(dto);
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
        }

        [HttpPost("{id:int}/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EquipmentFormDto dto){
            if (!ModelState.IsValid){
                return View(dto);
            }

            try{
                bool updated = await _equipmentService
                    .UpdateAsync(id, dto);

                if (!updated){
                    return NotFound();
                }

                TempData["SuccessMessage"]="Equipment updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch(ArgumentException){
                ModelState.AddModelError(
                    string.Empty,
                    "Please check the equipment details and image.");

                return View(dto);
            }
            catch (InvalidOperationException){
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to update equipment. Check existing bookings and try again.");

                return View(dto);
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
        }

        [HttpPost("{id:int}/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id){
            try{
                bool deleted = await _equipmentService
                    .DeleteAsync(id);

                if (!deleted){
                    return NotFound();
                }

                TempData["SuccessMessage"]="Equipment removed from marketplace successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException){
                TempData["ErrorMessage"]="Equipment could not be removed. Check existing bookings.";
                return RedirectToAction(nameof(Index));
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
        }
    }
}