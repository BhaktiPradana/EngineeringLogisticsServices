using System.ComponentModel.DataAnnotations;

namespace EngineeringLogisticService.ViewModels
{
    public class PartUpdateViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string PartNumber { get; set; }

        [StringLength(50)]
        public string Location { get; set; }

        [StringLength(100)]
        public string Supplier { get; set; }
    }
}
