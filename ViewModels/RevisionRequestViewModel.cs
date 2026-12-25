using System.ComponentModel.DataAnnotations;

namespace EngineeringLogisticService.ViewModels
{
    public class RevisionRequestViewModel
    {
        [Required]
        public int PartId { get; set; }
        [Required]
        [Range(0, int.MaxValue)]
        public int RevisedMinQty { get; set; }
        [Required]
        public string Reason { get; set; }
    }
}
