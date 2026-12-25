using EngineeringLogisticService.Models;
using System.ComponentModel.DataAnnotations;

namespace EngineeringLogisticService.ViewModels
{
    public class PartViewModel
    {
        public int Id { get; set; }
        public string PartNumber { get; set; }
        public string Description { get; set; }
        public int CurrentQty { get; set; }
        public int MinimumQty { get; set; }
        public string Location { get; set; }
        public string Supplier { get; set; }
        public string MachineName { get; set; }
        public string Remark { get; set; }
        public bool NeedsOrdering { get; set; }
        public string ImageFileName { get; set; }
    }
}
