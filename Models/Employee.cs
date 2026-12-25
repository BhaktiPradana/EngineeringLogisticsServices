using EngineeringLogisticService.Models;
using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EngineeringLogisticService.Models
{
    public class Employee : IdentityUser
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required]
        [StringLength(50)]
        public string EmployeeBadgeNumber { get; set; }

        [Required]
        [StringLength(30)]
        public string Department { get; set; }

        public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; }
        public virtual ICollection<RevisionRequest> RevisionRequests { get; set; }
    }
}
