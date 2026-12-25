using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
namespace EngineeringLogisticService.Models
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
