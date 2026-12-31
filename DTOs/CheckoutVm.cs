using FarmShare.Enums;

namespace FarmShare.DTOs
{
    public class CheckoutVm{
        public int BookingId{
            get; 
            set; 
        }

        public decimal Amount{ 
            get; 
            set; 
        }

        public PaymentStatus? PaymentStatus{ 
            get; 
            set; 
        }

        public string RazorpayKeyId{ 
            get; 
            set; 
        } = string.Empty;
    }
}