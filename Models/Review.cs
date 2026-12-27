using System.ComponentModel.DataAnnotations;

namespace FarmShare.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Required]
        public int BookingId { get; set; }

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }

        [Required]
        [MaxLength(500)]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        // Navigation property
        public Booking Booking { get; set; } = null!;
    }
}