using FarmShare.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FarmShare.DTOs;

namespace FarmShare.Controllers{
    [Authorize]
    [Route("payments")]
    public class PaymentController : Controller{
        private readonly IPaymentService _paymentService;

        public PaymentController(IPaymentService paymentService){
            _paymentService = paymentService;
        }

        [HttpGet("{bookingId:int}")]
        [Authorize(Roles = "Farmer")]
        public async Task<IActionResult> Checkout(int bookingId){
            try{
                var checkout = await _paymentService
                    .GetCheckoutAsync(bookingId);

                if (checkout == null){
                    return NotFound();
                }
                return View(checkout);
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
            catch (InvalidOperationException){
                return BadRequest(
                    "This booking is not eligible for payment.");
            }
        }

        [HttpPost("{bookingId:int}/order")]
        [Authorize(Roles = "Farmer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(int bookingId){
            try{
                var result = await _paymentService
                    .CreateOrderAsync(bookingId);

                return Ok(new{
                    orderId = result.OrderId,
                    amountPaise = result.AmountPaise,
                    currency = result.Currency,
                    keyId = result.KeyId
                });
            }
            catch (KeyNotFoundException){
                return NotFound(new{
                    message = "Booking not found."
                });
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
            catch (InvalidOperationException){
                return BadRequest(new{
                    message = "Unable to create payment order for this booking."
                });
            }
        }

        [HttpPost("{bookingId:int}/verify")]
        [Authorize(Roles = "Farmer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify(int bookingId,[FromBody] PaymentVerifyDto? dto){
            if (dto == null || !ModelState.IsValid){
                return BadRequest(new{
                    success = false,
                    message = "Invalid payment verification data."
                });
            }

            try{
                var result = await _paymentService
                    .VerifyAsync(bookingId, dto);

                if (!result.Success){
                    return BadRequest(new{
                        success = false,
                        message = result.Message
                    });
                }

                return Ok(new{
                    success = true,
                    message = result.Message
                });
            }
            catch (KeyNotFoundException){
                return NotFound(new
                {
                    success = false,
                    message = "Booking or payment not found."
                });
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
            catch (InvalidOperationException){
                return BadRequest(new{
                    success = false,
                    message = "Payment verification could not be completed."
                });
            }
        }

        [HttpPost("{bookingId:int}/cash")]
        [Authorize(Roles = "Provider")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmCash(int bookingId){
            try{
                var result = await _paymentService
                    .ConfirmCashAsync(bookingId);

                if (result.Success){
                    TempData["SuccessMessage"] = result.Message;
                }else{
                    TempData["ErrorMessage"] = result.Message;
                }

                return RedirectToAction(
                    "Details",
                    "Booking",
                    new { id = bookingId });
            }
            catch (KeyNotFoundException){
                return NotFound();
            }
            catch (UnauthorizedAccessException){
                return Forbid();
            }
            catch (InvalidOperationException){
                TempData["ErrorMessage"] =
                    "Cash payment cannot be confirmed for this booking.";

                return RedirectToAction(
                    "Details",
                    "Booking",
                    new { id = bookingId });
            }
        }
    }
}