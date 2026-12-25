using EngineeringLogisticService.Models;

namespace EngineeringLogisticService.ViewModels
{
    public class ManagerDashboardViewModel
    {
        public List<PartEditRequest> PendingEditRequests { get; set; }
        public List<PartDeleteRequest> PendingDeleteRequests { get; set; }
    }
}
