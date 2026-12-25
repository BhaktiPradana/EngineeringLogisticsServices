using System.ComponentModel.DataAnnotations;

namespace EngineeringLogisticService.ViewModels
{
    public class OutputPartViewModel
    {
        [Required]
        public string PartNumber { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity harus lebih dari 0.")]
        public int Quantity { get; set; }

        public string? Remarks { get; set; }
    }
}
