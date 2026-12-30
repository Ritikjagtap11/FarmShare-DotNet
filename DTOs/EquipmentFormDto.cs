using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace FarmShare.DTOs

{
    public class EquipmentFormDto{
        [Required]
        [StringLength(100)]
        public string Name{
            get;
            set;
        }= string.Empty;

        [Required]
        public string Category{
            get;
            set;
        } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description{ 
            get; 
            set; 
        }= string.Empty;

        [Required]
        [Range(typeof(decimal),"0.01", "9999999999.99")]
        public decimal PricePerDay{
            get;
            set;
        }

        [Required]
        [StringLength(100)]
        public string Location{
            get;
            set;
        }=string.Empty;

        public bool IsAvailable{  
            get; set; 
        }=true;

        public IFormFile? Image{
            get;
            set;
        }
    }
}
