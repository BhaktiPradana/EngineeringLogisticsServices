using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace EngineeringLogisticService.Models
{
    public class Part
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string PartNumber { get; set; }
        [Required]
        [StringLength(255)]
        public string Description { get; set; }

        [Required]
        public Department Department { get; set; }

        [Required]
        public int MinimumQty { get; set; }
        [Required]
        public int CurrentQty { get; set; } = 0;

        [StringLength(50)]
        public string Location { get; set; }

        [StringLength(100)]
        public string Supplier { get; set; }

        public string? MachineName { get; set; }
        [StringLength(255)]
        public string? ImageFileName { get; set; }

        public DateTime LastUpdated { get; set; }

        public bool IsDeleted { get; set; } = false;

        [StringLength(10)]
        public string? UOM { get; set; }

        [StringLength(50)]
        public string? ExpirationCalculation { get; set; }

        public DateTime? DateofExpired { get; set; }

        public virtual ICollection<InventoryTransaction> Transactions { get; set; }
        public virtual ICollection<RevisionRequest> RevisionRequests { get; set; }
    }
}
