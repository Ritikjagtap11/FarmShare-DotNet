using FarmShare.Enums;
using System.ComponentModel.DataAnnotations;

namespace FarmShare.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(254)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(512)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public ICollection<Equipment> EquipmentListings { get; set; }
            = new List<Equipment>();

        public ICollection<Booking> FarmerBookings { get; set; }
            = new List<Booking>();
    }
}