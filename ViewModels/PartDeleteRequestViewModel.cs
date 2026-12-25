using System.ComponentModel.DataAnnotations;

namespace EngineeringLogisticService.ViewModels
{
    public class PartDeleteRequestViewModel
    {
        [Required]
        public int PartId { get; set; }

        [Required(ErrorMessage = "Alasan penghapusan wajib diisi.")]
        [StringLength(500, MinimumLength = 10, ErrorMessage = "Alasan harus antara 10 s/d 500 karakter.")]
        public string Reason { get; set; }
    }
}
