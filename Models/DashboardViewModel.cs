using EngineeringLogisticService.Models;
using System.Collections.Generic;

namespace EngineeringLogisticService.ViewModels
{
    public class DashboardViewModel
    {
        public List<PartViewModel> TestingParts { get; set; }
        public List<PartViewModel> EquipmentParts { get; set; }
        public List<PartViewModel> ProcessParts { get; set; }
        public List<PartViewModel> ProductionParts { get; set; }
    }
}
