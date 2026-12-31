namespace FarmShare.DTOs
{
    public class EquipmentDetailsVm
    {
        public int Id { get; set; }

        public int ProviderId { get; set; }

        public string ProviderName { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal PricePerDay { get; set; }

        public string Location { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        public bool IsAvailable { get; set; }

        public double AverageRating { get; set; }

        public int TotalReviews { get; set; }

        public List<ReviewItemVm> Reviews { get; set; } = new();
    }
}