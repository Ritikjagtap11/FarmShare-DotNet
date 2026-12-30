namespace FarmShare.DTOs
{
    public class ProviderDashboardVm{
        public int EquipmentCount{ 
            get; 
            set; 
        }
        public int PendingRequests{ 
            get; 
            set; 
        }
        public int ActiveRentals{ 
            get; 
            set; 
        }
        public decimal CompletedRevenue{ 
            get; 
            set; 
        }
    }
}