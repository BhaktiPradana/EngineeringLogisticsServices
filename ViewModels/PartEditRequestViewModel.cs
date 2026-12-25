using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace EngineeringLogisticService.ViewModels
{
    public class PartEditRequestViewModel
    {
        [Required]
        public int PartId { get; set; }
        [Required]
        [StringLength(100)]
        public string RevisedPartNumber { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int RevisedCurrentQty { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int RevisedMinQty { get; set; }

        [StringLength(50)]
        public string RevisedLocation { get; set; }

        [StringLength(100)]
        public string RevisedSupplier { get; set; }
        [Display(Name = "Upload New Image (Optional)")]
        public IFormFile? RevisedPartImage { get; set; }
        public string? RevisedUOM { get; set; }
        public string? RevisedExpirationCalculation { get; set; }
        public DateTime? RevisedDateofExpired { get; set; }

        [Required(ErrorMessage = "Alasan perubahan wajib diisi.")]
        [StringLength(500)]
        public string Reason { get; set; }
        public string? RevisedMachineName { get; set; }
    }
}
