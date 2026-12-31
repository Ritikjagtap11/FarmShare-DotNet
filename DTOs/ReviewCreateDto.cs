using System.ComponentModel.DataAnnotations;

namespace FarmShare.DTOs
{
    public class ReviewCreateDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int BookingId { get; set; }

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }

        [Required]
        [StringLength(500)]
        public string Comment { get; set; } = string.Empty;
    }
}