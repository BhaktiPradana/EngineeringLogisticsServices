using EngineeringLogisticService.Data;
using EngineeringLogisticService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using EngineeringLogisticService.ViewModels;

namespace EngineeringLogisticService.Controllers
{
    [Authorize(Roles = "Manager")]
    public class ManagerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Employee> _userManager;

        public ManagerController(ApplicationDbContext context, UserManager<Employee> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> DashboardManager()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var userDepartment = currentUser.Department;

            var pendingEditRequests = await _context.PartEditRequests
                .Include(r => r.Part)
                .Include(r => r.RequestingEmployee)
                .Where(r => r.Part != null && r.Part.Department.ToString() == userDepartment && r.Status == RequestStatus.Pending)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            var pendingDeleteRequests = await _context.PartDeleteRequests
                .Include(r => r.Part)
                .Include(r => r.RequestingEmployee)
                .Where(r => r.Part != null && r.Part.Department.ToString() == userDepartment && r.Status == RequestStatus.Pending)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            var viewModel = new ManagerDashboardViewModel
            {
                PendingEditRequests = pendingEditRequests,
                PendingDeleteRequests = pendingDeleteRequests
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.PartEditRequests.Include(r => r.Part).FirstOrDefaultAsync(r => r.Id == id);
            if (request == null || request.Status != RequestStatus.Pending)
            {
                TempData["ErrorMessage"] = "Permintaan tidak valid atau sudah diproses.";
                return RedirectToAction(nameof(DashboardManager));
            }

            var part = request.Part;
            if (part == null)
            {
                TempData["ErrorMessage"] = "Part terkait tidak ditemukan.";
                return RedirectToAction(nameof(DashboardManager));
            }

            var manager = await _userManager.GetUserAsync(User);

            if (request.RevisedPartNumber != null) part.PartNumber = request.RevisedPartNumber;
            if (request.RevisedMinQty.HasValue) part.MinimumQty = request.RevisedMinQty.Value;
            if (request.RevisedLocation != null) part.Location = request.RevisedLocation;
            if (request.RevisedSupplier != null) part.Supplier = request.RevisedSupplier;
            part.LastUpdated = DateTime.UtcNow;

            if (request.StockAdjustmentQty.HasValue && request.StockAdjustmentQty != 0)
            {
                var adjustment = new InventoryTransaction
                {
                    PartId = part.Id,
                    EmployeeId = manager.Id,
                    TransactionType = request.StockAdjustmentQty > 0 ? "IN" : "OUT",
                    Quantity = Math.Abs(request.StockAdjustmentQty.Value),
                    Remarks = $"Stock Adjustment, approved by {manager.UserName}. Reason: {request.Reason}",
                    TransactionDate = DateTime.UtcNow
                };
                _context.InventoryTransactions.Add(adjustment);
            }

            request.Status = RequestStatus.Approved;
            request.ApprovingManagerId = manager.Id;
            request.ApprovalDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Permintaan untuk Part '{part.PartNumber}' berhasil disetujui.";
            return RedirectToAction(nameof(DashboardManager));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.PartEditRequests.Include(r => r.Part).FirstOrDefaultAsync(r => r.Id == id);
            if (request == null || request.Status != RequestStatus.Pending)
            {
                TempData["ErrorMessage"] = "Permintaan tidak valid atau sudah diproses.";
                return RedirectToAction(nameof(DashboardManager));
            }

            var manager = await _userManager.GetUserAsync(User);

            request.Status = RequestStatus.Rejected;
            request.ApprovingManagerId = manager.Id;
            request.ApprovalDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Permintaan untuk Part '{request.Part.PartNumber}' berhasil ditolak.";
            return RedirectToAction(nameof(DashboardManager));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveDelete(int id)
        {
            return RedirectToAction("ApproveDeleteRequest", "Inventory", new { requestId = id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectDelete(int id)
        {

            var request = await _context.PartDeleteRequests
                                        .Include(r => r.Part)
                                        .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null || request.Status != RequestStatus.Pending)
            {
                TempData["ErrorMessage"] = "Permintaan hapus tidak valid atau sudah diproses.";
                return RedirectToAction(nameof(DashboardManager));
            }

            var manager = await _userManager.GetUserAsync(User);
            request.Status = RequestStatus.Rejected;
            request.ApprovingManagerId = manager.Id;
            request.ApprovalDate = DateTime.UtcNow;

            _context.PartDeleteRequests.Update(request);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Permintaan hapus untuk Part '{request.Part?.PartNumber ?? "N/A"}' berhasil ditolak.";
            return RedirectToAction(nameof(DashboardManager));
        }
    }
}
