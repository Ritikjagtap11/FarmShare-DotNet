using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FarmShare.Models
{
    public class Equipment
    {
        public int Id { get; set; }

        [Required]
        public int ProviderId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(12,2)")]
        public decimal PricePerDay { get; set; }

        [Required]
        [MaxLength(100)]
        public string Location { get; set; } = string.Empty;

        [MaxLength(2048)]
        public string? ImageUrl { get; set; }

        [MaxLength(255)]
        public string? ImagePublicId { get; set; }

        public bool IsAvailable { get; set; } = true;

        // Navigation properties
        public User Provider { get; set; } = null!;

        public ICollection<Booking> Bookings { get; set; }
            = new List<Booking>();
    }
}