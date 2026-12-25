using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace EngineeringLogisticService.Models
{
    public class InventoryTransaction
    {
        [Key]
        public int Id { get; set; }

        public int PartId { get; set; }
        public string EmployeeId { get; set; }

        [Required]
        [StringLength(10)]
        public string TransactionType { get; set; }

        [Required]
        public int Quantity { get; set; }
        [StringLength(500)]
        public string? Remarks { get; set; }

        public DateTime TransactionDate { get; set; }

        public virtual Part Part { get; set; }
        public virtual Employee Employee { get; set; }
    }
}
