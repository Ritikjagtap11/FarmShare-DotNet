namespace FarmShare.DTOs
{
    public class ReviewItemVm
    {
        public int Id { get; set; }

        public string FarmerName { get; set; } = string.Empty;

        public int Rating { get; set; }

        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}