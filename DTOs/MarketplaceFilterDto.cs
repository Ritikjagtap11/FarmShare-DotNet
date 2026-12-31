using System.ComponentModel.DataAnnotations;

namespace FarmShare.DTOs
{
    public class MarketplaceFilterDto
    {
        [StringLength(100)]
        public string? Name { get; set; }

        public string? Category { get; set; }

        [StringLength(100)]
        public string? Location { get; set; }
    }
}