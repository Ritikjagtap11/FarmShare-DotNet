namespace FarmShare.DTOs
{
    public class EquipmentCardVm
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public decimal PricePerDay { get; set; }
        public string? ImageUrl { get; set; }
        public decimal? AverageRating { get; set; }
        public int ReviewCount { get; set; }
    }
}