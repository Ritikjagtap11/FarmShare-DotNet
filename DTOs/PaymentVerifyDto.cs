using System.ComponentModel.DataAnnotations;

namespace FarmShare.DTOs{
    public class PaymentVerifyDto{
        [Required]
        [StringLength(100)]
        public string RazorpayOrderId{ 
            get; 
            set; 
        } = string.Empty;

        [Required]
        [StringLength(100)]
        public string RazorpayPaymentId{ 
            get; 
            set; 
        } = string.Empty;

        [Required]
        [StringLength(64)]
        public string RazorpaySignature{ 
            get; 
            set; 
        } = string.Empty;
    }
}