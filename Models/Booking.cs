using FarmShare.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FarmShare.Models
{
    public class Booking
    {
        public int Id { get; set; }

        [Required]
        public int FarmerId { get; set; }

        [Required]
        public int EquipmentId { get; set; }

        [Required]
        public DateOnly StartDate { get; set; }

        [Required]
        public DateOnly EndDate { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal DailyRate { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        public BookingStatus Status { get; set; }
            = BookingStatus.Pending;

        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public User Farmer { get; set; } = null!;

        public Equipment Equipment { get; set; } = null!;

        public Payment? Payment { get; set; }

        public Review? Review { get; set; }
    }
}