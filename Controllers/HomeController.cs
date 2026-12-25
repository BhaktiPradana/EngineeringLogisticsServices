using EngineeringLogisticService.Data;
using EngineeringLogisticService.Models;
using EngineeringLogisticService.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;

namespace EngineeringLogisticService.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new DashboardViewModel
            {
                TestingParts = await GetPartsForDepartmentAsync(Department.Testing),
                EquipmentParts = await GetPartsForDepartmentAsync(Department.Equipment),
                ProcessParts = await GetPartsForDepartmentAsync(Department.Process),
                ProductionParts = await GetPartsForDepartmentAsync(Department.Production)
            };

            return View(viewModel);
        }
        private async Task<List<PartViewModel>> GetPartsForDepartmentAsync(Department department)
        {
            var parts = await _context.Parts
                .Where(p => p.Department == department && !p.IsDeleted)
                .Select(p => new PartViewModel
                {
                    Id = p.Id,
                    PartNumber = p.PartNumber,
                    Description = p.Description,
                    CurrentQty = p.CurrentQty,
                    MinimumQty = p.MinimumQty,
                    Location = p.Location,
                    Supplier = p.Supplier,
                    MachineName = p.MachineName,
                    ImageFileName = p.ImageFileName,
                    NeedsOrdering = (p.CurrentQty <= p.MinimumQty)
                })
                .ToListAsync();
            foreach (var part in parts)
            {
                if (part.NeedsOrdering)
                {
                    part.Remark = part.CurrentQty <= 0 ? "OUT OF STOCK" : "ORDER IMMEDIATELY";
                }
                else
                {
                    part.Remark = "QTY is sufficient";
                }
            }
            return parts
                .OrderByDescending(p => p.NeedsOrdering)
                .ThenBy(p => p.PartNumber)
                .ToList();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
