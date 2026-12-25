using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
namespace EngineeringLogisticService.Models
{
    public enum RequestStatus { Pending, Approved, Rejected }

    public class RevisionRequest
    {
        [Key]
        public int Id { get; set; }

        public int PartId { get; set; }
        public string RequestingEmployeeId { get; set; }

        public int CurrentMinQty { get; set; }
        public int RevisedMinQty { get; set; }

        [Required]
        [StringLength(255)]
        public string Reason { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        public string? ApproverId { get; set; }
        public DateTime RequestDate { get; set; }
        public DateTime? ApprovalDate { get; set; }

        public virtual Part Part { get; set; }
        public virtual Employee RequestingEmployee { get; set; }
    }
}
