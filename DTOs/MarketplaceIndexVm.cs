namespace FarmShare.DTOs
{
    public class MarketplaceIndexVm
    {
        public MarketplaceFilterDto Filter { get; set; }
            = new MarketplaceFilterDto();

        public IReadOnlyList<EquipmentCardVm> Equipment { get; set; }
            = Array.Empty<EquipmentCardVm>();
    }
}