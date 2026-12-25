using System.ComponentModel.DataAnnotations;
using EngineeringLogisticService.Models;
using Microsoft.AspNetCore.Http;

namespace EngineeringLogisticService.ViewModels
{
    public class InputPartViewModel
    {
        [Required]
        public string PartNumber { get; set; }

        [Required(ErrorMessage = "Deskripsi / Part Name tidak boleh kosong.")]
        [StringLength(255)]
        [Display(Name = "Description / Part Name")]
        public string Description { get; set; }

        [Required]
        public Department Department { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        public int? MinimumQty { get; set; }

        public string Location { get; set; }

        public string Supplier { get; set; }
        [Display(Name = "Machine Name (Optional)")]
        public string? MachineName { get; set; }

        [Display(Name = "Part Image (Optional)")]
        public IFormFile? PartImage { get; set; }
        public string? UOM { get; set; }
        public string? ExpirationCalculation { get; set; }
        public DateTime? DateofExpired { get; set; }
    }
}
