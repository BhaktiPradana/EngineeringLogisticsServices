using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EngineeringLogisticService.Models
{
    public class PartEditRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PartId { get; set; }
        [ForeignKey("PartId")]
        public virtual Part Part { get; set; }

        [Required]
        public string RequestingEmployeeId { get; set; }
        [ForeignKey("RequestingEmployeeId")]
        public virtual Employee RequestingEmployee { get; set; }

        public string? ApprovingManagerId { get; set; }
        [ForeignKey("ApprovingManagerId")]
        public virtual Employee? ApprovingManager { get; set; }

        [Required]
        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        [Required]
        [StringLength(500)]
        public string Reason { get; set; }

        public string OriginalPartNumber { get; set; }
        public int OriginalMinQty { get; set; }
        public string OriginalLocation { get; set; }
        public string OriginalSupplier { get; set; }
        public string? OriginalImageFileName { get; set; }
        public string? OriginalMachineName { get; set; }
        public string? RevisedPartNumber { get; set; }
        public string? OriginalUOM { get; set; }
        public string? OriginalExpirationCalculation { get; set; }
        public DateTime? OriginalDateofExpired { get; set; }
        public int? RevisedMinQty { get; set; }
        public string? RevisedLocation { get; set; }
        public string? RevisedSupplier { get; set; }
        public string? RevisedImageFileName { get; set; }
        public string? RevisedMachineName { get; set; }
        public int? StockAdjustmentQty { get; set; }
        public string? RevisedUOM { get; set; }
        public string? RevisedExpirationCalculation { get; set; }
        public DateTime? RevisedDateofExpired { get; set; }

        public DateTime RequestDate { get; set; }
        public DateTime? ApprovalDate { get; set; }
    }

}
