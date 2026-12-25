using System;
using System.ComponentModel.DataAnnotations;

namespace EngineeringLogisticService.Models
{
    public class PartDeleteRequest
    {
        public int Id { get; set; }

        [Required]
        public int PartId { get; set; }
        public virtual Part Part { get; set; }

        [Required]
        public string RequestingEmployeeId { get; set; }
        public virtual Employee RequestingEmployee { get; set; }

        [Required]
        [StringLength(500)]
        public string Reason { get; set; }

        [Required]
        public RequestStatus Status { get; set; }

        public DateTime RequestDate { get; set; }

        public string ApprovingManagerId { get; set; }
        public virtual Employee ApprovingManager { get; set; }

        public DateTime? ApprovalDate { get; set; }
    }
}
