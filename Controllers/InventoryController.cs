using EngineeringLogisticService.Data;
using EngineeringLogisticService.Models;
using EngineeringLogisticService.Services;
using EngineeringLogisticService.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EngineeringLogisticService.Controllers
{
    [Authorize]
    public class InventoryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Employee> _userManager;
        private readonly IEmailService _emailService;
        private readonly IFtpService _ftpService;
        private readonly ILogger<InventoryController> _logger;

        public InventoryController(
            ApplicationDbContext context,
            UserManager<Employee> userManager,
            IEmailService emailService,
            IFtpService ftpService,
            ILogger<InventoryController> logger)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
            _ftpService = ftpService;
            _logger = logger;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestPartDelete(PartDeleteRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var error = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault();
                return Json(new { success = false, message = error?.ErrorMessage ?? "Data yang dikirim tidak valid." });
            }

            var part = await _context.Parts.FindAsync(model.PartId);
            if (part == null)
            {
                return Json(new { success = false, message = "Part tidak ditemukan." });
            }

            var existingRequest = await _context.PartDeleteRequests
                .FirstOrDefaultAsync(r => r.PartId == model.PartId && r.Status == RequestStatus.Pending);
            if (existingRequest != null)
            {
                return Json(new { success = false, message = "Permintaan hapus untuk part ini sudah ada dan sedang menunggu approval." });
            }

            var currentUser = await _userManager.GetUserAsync(User);

            var deleteRequest = new PartDeleteRequest
            {
                PartId = part.Id,
                RequestingEmployeeId = currentUser.Id,
                Reason = model.Reason,
                Status = RequestStatus.Pending,
                RequestDate = DateTime.UtcNow
            };

            _context.PartDeleteRequests.Add(deleteRequest);
            await _context.SaveChangesAsync();

            try
            {
                var managers = await _userManager.GetUsersInRoleAsync("Manager");
                var departmentManager = managers.FirstOrDefault(m => m.Department.Equals(part.Department.ToString(), StringComparison.OrdinalIgnoreCase));

                if (departmentManager != null)
                {
                    var subject = $"⚠️ PERMINTAAN HAPUS Part: {part.PartNumber}";
                    var messageBody = $@"
                        <p>Halo {departmentManager.UserName},</p>
                        <p>Anda menerima permintaan untuk <strong>MENGHAPUS</strong> part dari {currentUser.UserName}.</p>
                        <table border='1' cellpadding='5' style='border-collapse: collapse;'>
                            <tr><th>Part Number</th><td>{part.PartNumber}</td></tr>
                            <tr><th>Description</th><td>{part.Description}</td></tr>
                            <tr><th>Alasan</th><td><strong>{model.Reason}</strong></td></tr>
                        </table>
                        <br>
                        <p style='color:red;'><strong>Peringatan:</strong> Menyetujui ini akan menghapus part dari dashboard. Tindakan ini disarankan hanya untuk part yang sudah *obsolete* atau tidak akan digunakan lagi.</p>
                        <p>Silakan login ke dashboard (di bagian approval manager) untuk memproses permintaan ini.</p>";

                    await _emailService.SendEmailAsync(new List<string> { departmentManager.Email }, subject, messageBody);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gagal mengirim email notifikasi penghapusan part.");
            }

            return Json(new { success = true, message = "Permintaan penghapusan berhasil diajukan. Menunggu approval manajer." });
        }
        [HttpPost]
        [Authorize(Roles = "Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveDeleteRequest(int requestId)
        {
            var request = await _context.PartDeleteRequests.Include(r => r.Part).FirstOrDefaultAsync(r => r.Id == requestId);
            if (request == null || request.Status != RequestStatus.Pending)
            {
                return Json(new { success = false, message = "Permintaan tidak valid atau sudah diproses." });
            }

            var part = request.Part;
            if (part == null)
            {
                request.Status = RequestStatus.Rejected;
                request.ApprovingManagerId = (await _userManager.GetUserAsync(User)).Id;
                _context.PartDeleteRequests.Update(request);
                await _context.SaveChangesAsync();
                return Json(new { success = false, message = "Part terkait tidak ditemukan (mungkin sudah dihapus)." });
            }

            var manager = await _userManager.GetUserAsync(User);

            part.IsDeleted = true;
            part.LastUpdated = DateTime.UtcNow;
            _context.Parts.Update(part);

            request.Status = RequestStatus.Approved;
            request.ApprovingManagerId = manager.Id;
            request.ApprovalDate = DateTime.UtcNow;
            _context.PartDeleteRequests.Update(request);

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = $"Part {part.PartNumber} telah berhasil dihapus (soft delete) dan tidak akan tampil di dashboard." });
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> CheckPartNumber(string partNumber)
        {
            if (string.IsNullOrWhiteSpace(partNumber))
            {
                return Json(new { exists = false });
            }
            var part = await _context.Parts
                .FirstOrDefaultAsync(p => p.PartNumber == partNumber);

            if (part == null)
            {
                return Json(new { exists = false });
            }
            var currentQty = part.CurrentQty;

            return Json(new
            {
                exists = true,
                partId = part.Id,
                description = part.Description,
                minimumQty = part.MinimumQty,
                location = part.Location,
                supplier = part.Supplier,
                machineName = part.MachineName,
                currentQty = currentQty,
                uom = part.UOM,
                expirationCalculation = part.ExpirationCalculation,
                dateofExpired = part.DateofExpired?.ToString("yyyy-MM-dd")
            });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OutputPart(OutputPartViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
                return Json(new { success = false, message = errors.FirstOrDefault()?.ErrorMessage ?? "Data tidak valid." });
            }
            var part = await _context.Parts
                .FirstOrDefaultAsync(p => p.PartNumber == model.PartNumber);

            if (part == null)
            {
                return Json(new { success = false, message = "Part Number tidak ditemukan di database." });
            }
            if (part.CurrentQty < model.Quantity)
            {
                return Json(new { success = false, message = $"Stok tidak mencukupi. Stok saat ini hanya {part.CurrentQty}." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            part.CurrentQty -= model.Quantity;
            part.LastUpdated = DateTime.UtcNow;
            _context.Parts.Update(part);

            var transaction = new InventoryTransaction
            {
                Part = part,
                Employee = currentUser,
                TransactionType = "OUT",
                Quantity = model.Quantity,
                Remarks = model.Remarks,
                TransactionDate = DateTime.UtcNow
            };

            _context.InventoryTransactions.Add(transaction);
            await _context.SaveChangesAsync();
            var newCurrentQty = part.CurrentQty;
            if (newCurrentQty <= part.MinimumQty)
            {
                await SendLowStockNotificationEmail(part);
            }

            return Json(new { success = true, message = "Barang berhasil dikeluarkan!", partNumber = part.PartNumber });
        }
        private async Task SendLowStockNotificationEmail(Part part)
        {
            List<Attachment> emailAttachments = new List<Attachment>();
            MemoryStream imageStream = null;

            if (!string.IsNullOrEmpty(part.ImageFileName))
            {
                try
                {
                    byte[] imageBytes = await _ftpService.DownloadFileBytesAsync(part.ImageFileName);
                    imageStream = new MemoryStream(imageBytes);

                    var contentType = new System.Net.Mime.ContentType(GetMimeType(part.ImageFileName));
                    Attachment partImageAttachment = new Attachment(imageStream, part.ImageFileName, contentType.MediaType);
                    partImageAttachment.ContentId = "partImage";
                    emailAttachments.Add(partImageAttachment);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to download FTP image {FileName} for email notification.", part.ImageFileName);
                }
            }

            try
            {
                var toEmails = new List<string> { "logistics-team@example.com" };
                var ccEmails = new List<string> { };

                string deptManagerEmail = GetDepartmentManagerEmail(part.Department);
                if (!string.IsNullOrEmpty(deptManagerEmail))
                {
                    ccEmails.Add(deptManagerEmail);
                }
                var currentQty = part.CurrentQty;

                var subject = $"⚠️ URGENT: Low Stock Alert for {part.PartNumber}";
                var statusColor = currentQty <= 0 ? "#d9534f" : "#f0ad4e";
                var statusText = currentQty <= 0 ? "OUT OF STOCK" : "LOW STOCK";

                var messageBody = $@"
                        <!DOCTYPE html>
                        <html>
                        <head>
                        <style>
                            body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; margin: 0; padding: 0; background-color: #f8f9fa; }}
                            .container {{ padding: 20px; max-width: 600px; margin: 20px auto; background-color: #ffffff; border-left: 4px solid {statusColor}; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }}
                            .header {{ padding: 10px 20px; background-color: #343a40; color: #ffffff; text-align: center; }}
                            .header h2 {{ margin: 0; }}
                            .content {{ padding: 20px; }}
                            .content p {{ line-height: 1.6; color: #495057; }}
                            .alert-box {{ background-color: {statusColor}; color: white; padding: 15px; text-align: center; font-size: 1.2em; font-weight: bold; margin-bottom: 20px; border-radius: 4px; }}
                            .details-table {{ width: 100%; border-collapse: collapse; margin-top: 20px; }}
                            .details-table th, .details-table td {{ padding: 12px 15px; border: 1px solid #dee2e6; text-align: left; }}
                            .details-table th {{ background-color: #f2f2f2; font-weight: 600; color: #495057; }}
                            .part-number {{ font-size: 1.1em; font-weight: bold; color: #007bff; }}
                            .footer {{ margin-top: 20px; font-size: 0.9em; text-align: center; color: #6c757d; }}
                            .action-button {{ display: inline-block; background-color: #007bff; color: #ffffff; padding: 10px 20px; text-decoration: none; border-radius: 5px; margin-top: 20px; }}
                        </style>
                        </head>
                        <body>
                            <div class='container'>
                                <div class='header'>
                                    <h2>Inventory System Notification</h2>
                                </div>
                                <div class='content'>
                                    <div class='alert-box'>{statusText}</div>
                                    <p>Dear All,</p>
                                    <p>This is an automated notification that the stock for the part below has reached a critical level and requires <strong>immediate action</strong>.</p>

                                    <table class='details-table'>
                                        <tr>
                                            <th>Detail</th>
                                            <th>Information</th>
                                        </tr>
                                        <tr>
                                            <td><strong>Part Number</strong></td>
                                            <td class='part-number'>{part.PartNumber}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Description</strong></td>
                                            <td>{part.Description}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Supplier</strong></td>
                                            <td>{part.Supplier ?? "N/A"}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Location</strong></td>
                                            <td>{part.Location ?? "N/A"}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Minimum Stock</strong></td>
                                            <td>{part.MinimumQty}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Current Stock</strong></td>
                                            <td style='color:{statusColor}; font-weight:bold;'>{currentQty}</td>
                                        </tr>
                                    </table>

                                    <p style='text-align:center;'>
                                        Please take the necessary steps to reorder this part as soon as possible.
                                        <br>
                                        <a href='{Request.Scheme}://{Request.Host}/ELS/{part.Id}' class='action-button'>View Part Details</a>
                                    </p>
                                </div>
                                <div class='footer'>
                                    This is an automated email sent from the Engineering Logistic Service.
                                </div>
                            </div>
                        </body>
                        </html>";
                if (emailAttachments.Any())
                {
                    messageBody = messageBody.Replace("", $"<h4 style='text-align:center; margin-top: 20px;'>Part Image</h4><p style='text-align:center;'><img src='cid:partImage' style='max-width:400px; height:auto; border:1px solid #ccc;' alt='Image for {part.PartNumber}'></p>");
                }
                else
                {
                    messageBody = messageBody.Replace("", "");
                }

                await _emailService.SendEmailAsync(toEmails, subject, messageBody, ccEmails, emailAttachments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send low stock email for PartNumber {PartNumber}", part.PartNumber);
                foreach (var att in emailAttachments)
                {
                    att.ContentStream?.Dispose();
                    att.Dispose();
                }
                imageStream?.Dispose();
            }
        }
        private string GetMimeType(string fileName)
        {
            string mimeType = "application/octet-stream";
            string ext = Path.GetExtension(fileName).ToLowerInvariant();
            switch (ext)
            {
                case ".jpg":
                case ".jpeg":
                    mimeType = "image/jpeg";
                    break;
                case ".png":
                    mimeType = "image/png";
                    break;
                case ".gif":
                    mimeType = "image/gif";
                    break;
            }
            return mimeType;
        }
        private string GetDepartmentManagerEmail(Department department)
        {
            switch (department)
            {

             default:
                    return null;
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetPartImage(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return NotFound();
            }

            try
            {
                byte[] imageBytes = await _ftpService.DownloadFileBytesAsync(fileName);
                string mimeType = GetMimeType(fileName);
                return File(imageBytes, mimeType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve FTP image {FileName}", fileName);
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestPartEdit(PartEditRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var error = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault();
                return Json(new { success = false, message = error?.ErrorMessage ?? "Data yang dikirim tidak valid." });
            }

            var part = await _context.Parts.FirstOrDefaultAsync(p => p.Id == model.PartId);
            if (part == null)
            {
                return Json(new { success = false, message = "Part tidak ditemukan." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var currentQty = part.CurrentQty;
            string revisedImageFileName = null;
            if (model.RevisedPartImage != null && model.RevisedPartImage.Length > 0)
            {
                try
                {
                    string safePartNumber = Path.GetInvalidFileNameChars()
                        .Aggregate(model.RevisedPartNumber, (current, c) => current.Replace(c.ToString(), "_"));
                    string extension = Path.GetExtension(model.RevisedPartImage.FileName);
                    string targetFileName = $"{safePartNumber}_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";
                    revisedImageFileName = await _ftpService.UploadFileAsync(model.RevisedPartImage, targetFileName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "FTP Upload failed during Edit Request for PartNumber {PartNumber}, FileName {FileName}", model.RevisedPartNumber, model.RevisedPartImage.FileName);
                }
            }
            var editRequest = new PartEditRequest
            {
                PartId = part.Id,
                RequestingEmployeeId = currentUser.Id,
                Reason = model.Reason,
                Status = RequestStatus.Pending,
                RequestDate = DateTime.UtcNow,

                OriginalPartNumber = part.PartNumber,
                OriginalMinQty = part.MinimumQty,
                OriginalLocation = part.Location,
                OriginalSupplier = part.Supplier,
                OriginalImageFileName = part.ImageFileName,
                OriginalMachineName = part.MachineName,

                OriginalUOM = part.UOM,
                OriginalExpirationCalculation = part.ExpirationCalculation,
                OriginalDateofExpired = part.DateofExpired,

                RevisedPartNumber = model.RevisedPartNumber != part.PartNumber ? model.RevisedPartNumber : null,
                RevisedMinQty = model.RevisedMinQty != part.MinimumQty ? model.RevisedMinQty : (int?)null,
                RevisedLocation = model.RevisedLocation != part.Location ? model.RevisedLocation : null,
                RevisedSupplier = model.RevisedSupplier != part.Supplier ? model.RevisedSupplier : null,
                RevisedImageFileName = revisedImageFileName,
                RevisedMachineName = model.RevisedMachineName != part.MachineName ? model.RevisedMachineName : null,
                StockAdjustmentQty = model.RevisedCurrentQty != currentQty ? model.RevisedCurrentQty - currentQty : (int?)null,

                RevisedUOM = model.RevisedUOM != part.UOM ? model.RevisedUOM : null,
                RevisedExpirationCalculation = model.RevisedExpirationCalculation != part.ExpirationCalculation ? model.RevisedExpirationCalculation : null,
                RevisedDateofExpired = model.RevisedDateofExpired != part.DateofExpired ? model.RevisedDateofExpired : (DateTime?)null
            };

            _context.PartEditRequests.Add(editRequest);
            await _context.SaveChangesAsync();
            try
            {
                var managers = await _userManager.GetUsersInRoleAsync("Manager");
                var departmentManager = managers.FirstOrDefault(m => m.Department.Equals(part.Department.ToString(), StringComparison.OrdinalIgnoreCase));

                if (departmentManager != null)
                {
                    var subject = $"Permintaan Perubahan Data untuk Part: {part.PartNumber}";
                    var messageBuilder = new StringBuilder();
                    messageBuilder.Append($"<p>Halo {departmentManager.UserName},</p>");
                    messageBuilder.Append($"<p>Anda menerima permintaan perubahan data part dari {currentUser.UserName}:</p>");
                    messageBuilder.Append("<ul>");
                    messageBuilder.Append($"<li><strong>Part Number:</strong> {part.PartNumber}</li>");
                    messageBuilder.Append($"<li><strong>Alasan:</strong> {model.Reason}</li>");
                    messageBuilder.Append("</ul>");
                    messageBuilder.Append("<h4>Detail Perubahan:</h4>");
                    messageBuilder.Append("<table border='1' cellpadding='5' style='border-collapse: collapse;'><tr><th>Field</th><th>Data Lama</th><th>Data Baru</th></tr>");

                    if (editRequest.RevisedPartNumber != null)
                        messageBuilder.Append($"<tr><td>Part Number</td><td>{part.PartNumber}</td><td>{editRequest.RevisedPartNumber}</td></tr>");
                    if (editRequest.StockAdjustmentQty != null)
                        messageBuilder.Append($"<tr><td>Current QTY</td><td>{currentQty}</td><td>{model.RevisedCurrentQty} ({editRequest.StockAdjustmentQty:+#;-#;0})</td></tr>");
                    if (editRequest.RevisedMinQty != null)
                        messageBuilder.Append($"<tr><td>Minimum QTY</td><td>{part.MinimumQty}</td><td>{editRequest.RevisedMinQty}</td></tr>");
                    if (editRequest.RevisedLocation != null)
                        messageBuilder.Append($"<tr><td>Lokasi</td><td>{part.Location}</td><td>{editRequest.RevisedLocation}</td></tr>");
                    if (editRequest.RevisedMachineName != null)
                        messageBuilder.Append($"<tr><td>Machine Name</td><td>{part.MachineName}</td><td>{editRequest.RevisedMachineName}</td></tr>");
                    if (editRequest.RevisedSupplier != null)
                        messageBuilder.Append($"<tr><td>Supplier</td><td>{part.Supplier}</td><td>{editRequest.RevisedSupplier}</td></tr>");
                    if (editRequest.RevisedImageFileName != null)
                        messageBuilder.Append($"<tr><td>Part Image</td><td>{part.ImageFileName ?? "N/A"}</td><td>{editRequest.RevisedImageFileName} (New Upload)</td></tr>");

                    messageBuilder.Append("</table>");
                    messageBuilder.Append("<p>Silakan login ke dashboard untuk melakukan approval atau rejection.</p>");

                    await _emailService.SendEmailAsync(new List<string> { departmentManager.Email }, subject, messageBuilder.ToString());
                }
            }
            catch (Exception ex)
            {
            }

            return Json(new { success = true, message = "Permintaan perubahan berhasil diajukan dan notifikasi telah dikirim ke manajer." });
        }
        [HttpPost]
        [Authorize(Roles = "Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveEditRequest(int requestId)
        {
            var request = await _context.PartEditRequests.Include(r => r.Part).FirstOrDefaultAsync(r => r.Id == requestId);
            if (request == null || request.Status != RequestStatus.Pending)
            {
                return Json(new { success = false, message = "Permintaan tidak valid atau sudah diproses." });
            }

            var part = request.Part;
            if (part == null)
            {
                return Json(new { success = false, message = "Part terkait tidak ditemukan." });
            }

            var manager = await _userManager.GetUserAsync(User);
            var transactionList = new List<object>();

            if (request.RevisedPartNumber != null) part.PartNumber = request.RevisedPartNumber;
            if (request.RevisedMinQty.HasValue) part.MinimumQty = request.RevisedMinQty.Value;
            if (request.RevisedLocation != null) part.Location = request.RevisedLocation;
            if (request.RevisedSupplier != null) part.Supplier = request.RevisedSupplier;
            if (request.RevisedMachineName != null) part.MachineName = request.RevisedMachineName;

            if (request.RevisedUOM != null) part.UOM = request.RevisedUOM;
            if (request.RevisedExpirationCalculation != null) part.ExpirationCalculation = request.RevisedExpirationCalculation;
            if (request.RevisedDateofExpired.HasValue) part.DateofExpired = request.RevisedDateofExpired;

            if (request.RevisedImageFileName != null)
            {
                if (!string.IsNullOrEmpty(part.ImageFileName) && part.ImageFileName != request.RevisedImageFileName)
                {
                    try
                    {
                        await _ftpService.DeleteFileAsync(part.ImageFileName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Gagal menghapus file FTP lama {FileName} saat approval edit.", part.ImageFileName);
                    }
                }
                part.ImageFileName = request.RevisedImageFileName;
            }
            part.LastUpdated = DateTime.UtcNow;

            _context.Parts.Update(part);

            if (request.StockAdjustmentQty.HasValue && request.StockAdjustmentQty != 0)
            {
                part.CurrentQty += request.StockAdjustmentQty.Value;
                if (part.CurrentQty < 0)
                {
                    part.CurrentQty = 0;
                }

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

            part.LastUpdated = DateTime.UtcNow;
            _context.Parts.Update(part);

            request.Status = RequestStatus.Approved;
            request.ApprovingManagerId = manager.Id;
            request.ApprovalDate = DateTime.UtcNow;
            _context.PartEditRequests.Update(request);

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Perubahan berhasil disetujui dan data telah diperbarui." });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InputPart(InputPartViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Data input tidak valid." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var part = await _context.Parts.FirstOrDefaultAsync(p => p.PartNumber == model.PartNumber);
            string partImageFileName = null;
            string imageUploadError = null;

            if (model.PartImage != null && model.PartImage.Length > 0)
            {
                try
                {
                    string safePartNumber = Path.GetInvalidFileNameChars()
                                               .Aggregate(model.PartNumber, (current, c) => current.Replace(c.ToString(), "_"));
                    string extension = Path.GetExtension(model.PartImage.FileName);
                    string targetFileName = $"{safePartNumber}_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";
                    partImageFileName = await _ftpService.UploadFileAsync(model.PartImage, targetFileName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "FTP Upload failed for PartNumber {PartNumber}, FileName {FileName}", model.PartNumber, model.PartImage.FileName);
                    imageUploadError = $"Part saved, but image upload failed: {ex.Message}. Please check logs for details.";
                    partImageFileName = null;
                }
            }

            if (part == null)
            {
                Department partDepartment;
                if (await _userManager.IsInRoleAsync(currentUser, "Staff"))
                {
                    if (Enum.TryParse<Department>(currentUser.Department, true, out Department userDept))
                    {
                        partDepartment = userDept;
                    }
                    else
                    {
                        return Json(new { success = false, message = $"Department user '{currentUser.Department}' tidak valid." });
                    }
                }
                else
                {
                    partDepartment = model.Department;
                }
                part = new Part
                {
                    PartNumber = model.PartNumber,
                    Description = model.Description,
                    Department = partDepartment,
                    MinimumQty = model.MinimumQty ?? 0,
                    Location = model.Location,
                    Supplier = model.Supplier,
                    MachineName = model.MachineName,
                    ImageFileName = partImageFileName,
                    CurrentQty = model.Quantity,
                    UOM = model.UOM,
                    ExpirationCalculation = model.ExpirationCalculation,
                    DateofExpired = model.DateofExpired,
                    LastUpdated = DateTime.UtcNow
                };
                _context.Parts.Add(part);
            }
            else
            {
                if (await _userManager.IsInRoleAsync(currentUser, "Staff") &&
                        !part.Department.ToString().Equals(currentUser.Department, StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new { success = false, message = $"Part ini ({part.PartNumber}) milik department {part.Department}. Anda tidak bisa menambah stok." });
                }
                part.Description = model.Description;
                part.Location = model.Location;
                part.Supplier = model.Supplier;
                part.MachineName = model.MachineName;
                part.UOM = model.UOM;
                part.ExpirationCalculation = model.ExpirationCalculation;
                part.DateofExpired = model.DateofExpired;
                part.CurrentQty += model.Quantity;
                if (partImageFileName != null)
                {
                    if (!string.IsNullOrEmpty(part.ImageFileName) && part.ImageFileName != partImageFileName)
                    {
                        try
                        {
                            await _ftpService.DeleteFileAsync(part.ImageFileName);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Gagal menghapus file FTP lama {FileName} saat input part.", part.ImageFileName);
                        }
                    }
                    part.ImageFileName = partImageFileName;
                }
                part.LastUpdated = DateTime.UtcNow;
                _context.Parts.Update(part);
            }

            var transaction = new InventoryTransaction
            {
                Part = part,
                Employee = currentUser,
                TransactionType = "IN",
                Quantity = model.Quantity,
                TransactionDate = DateTime.UtcNow
            };
            _context.InventoryTransactions.Add(transaction);

            await _context.SaveChangesAsync();
            string message = imageUploadError ?? "Part berhasil disimpan!";
            return Json(new { success = true, message = message, partNumber = part.PartNumber });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestRevision(RevisionRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Data revisi tidak valid." });
            }

            var part = await _context.Parts.FindAsync(model.PartId);
            if (part == null)
            {
                return Json(new { success = false, message = "Part tidak ditemukan." });
            }

            var currentUser = await _userManager.GetUserAsync(User);

            var revisionRequest = new RevisionRequest
            {
                PartId = model.PartId,
                RequestingEmployeeId = currentUser.Id,
                CurrentMinQty = part.MinimumQty,
                RevisedMinQty = model.RevisedMinQty,
                Reason = model.Reason,
                Status = RequestStatus.Pending,
                RequestDate = DateTime.UtcNow
            };

            _context.RevisionRequests.Add(revisionRequest);
            await _context.SaveChangesAsync();

            try
            {

                var managers = await _userManager.GetUsersInRoleAsync("Manager");
                var departmentManager = managers.FirstOrDefault(m => m.Department.Equals(part.Department.ToString(), StringComparison.OrdinalIgnoreCase));

                if (departmentManager != null)
                {
                    var subject = $"Permintaan Revisi Min QTY untuk Part: {part.PartNumber}";
                    var message = $@"
                        <p>Halo {departmentManager.UserName},</p>
                        <p>Anda menerima permintaan revisi Minimum QTY baru:</p>
                        <ul>
                            <li><strong>Part Number:</strong> {part.PartNumber}</li>
                            <li><strong>Pemohon:</strong> {currentUser.UserName}</li>
                            <li><strong>QTY Saat Ini:</strong> {part.MinimumQty}</li>
                            <li><strong>QTY Revisi:</strong> {model.RevisedMinQty}</li>
                            <li><strong>Alasan:</strong> {model.Reason}</li>
                        </ul>
                        <p>Silakan login ke dashboard untuk melakukan approval atau rejection.</p>
                        <p>Terima kasih.</p>";

                    await _emailService.SendEmailAsync(new List<string> { departmentManager.Email }, subject, message);
                }
            }
            catch (Exception ex)
            {

            }

            return Json(new { success = true, message = "Permintaan revisi berhasil diajukan dan notifikasi telah dikirim ke manajer." });
        }
        [HttpGet]
        public async Task<IActionResult> GenerateBarcode(string partNumber)
        {
            if (string.IsNullOrEmpty(partNumber))
            {
                return BadRequest("Part number tidak boleh kosong.");
            }
            var part = await _context.Parts
                .FirstOrDefaultAsync(p => p.PartNumber == partNumber);

            if (part == null)
            {
                return NotFound("Part tidak ditemukan.");
            }
            var currentQty = part.CurrentQty;
            var writer = new BarcodeWriter<Bitmap>
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Height = 80,
                    Width = 250,
                    Margin = 10
                },
                Renderer = new ZXing.Windows.Compatibility.BitmapRenderer()
            };
            var bitmap = writer.Write(part.PartNumber);

            string barcodeBase64;
            using (var ms = new MemoryStream())
            {
                bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                barcodeBase64 = Convert.ToBase64String(ms.ToArray());
            }
            var htmlContent = $@"
            <html>
            <head>
                <title>Cetak Barcode - {part.PartNumber}</title>
                <style>
                    body {{ font-family: sans-serif; margin: 20px; }}
                    .container {{ border: 1px solid black; padding: 10px; width: 350px; text-align: center; }}
                    .info {{ text-align: left; margin-top: 10px; font-size: 0.9em; }}
                    h3 {{ margin: 0 0 5px 0; font-size: 1.1em; }}
                    h4.qty {{ margin: 5px 0; font-size: 1.0em; font-weight: bold; }}
                    p {{ margin: 3px 0; }}
                    img {{ margin-bottom: 5px; max-width: 100%; height: auto; }}
                    .print-button {{ margin-top: 20px; padding: 10px 20px; font-size: 16px; cursor: pointer; }}
                    @media print {{
                        .print-button {{ display: none; }}
                        @page {{ margin: 5mm; }}
                        body {{ margin: 0; }}
                    }}
                </style>
            </head>
            <body onload='window.print()'>
                <div class='container'>
                    <h3>{part.PartNumber}</h3>
                    <h4 class='qty'>QTY: {currentQty}</h4> <img src='data:image/png;base64,{barcodeBase64}' alt='Barcode for {part.PartNumber}' />
                    <div class='info'>
                        <p><strong>Lokasi:</strong> {(!string.IsNullOrEmpty(part.Location) ? part.Location : "-")}</p>
                        <p><strong>Supplier:</strong> {(!string.IsNullOrEmpty(part.Supplier) ? part.Supplier : "-")}</p>
                    </div>
                </div>
                <div style='text-align: center;'>
                    <button class='print-button' onclick='window.print()'>Cetak Ulang</button>
                </div>
            </body>
            </html>";
            return Content(htmlContent, "text/html");
        }
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ExportToCsv(Department department)
        {
            var parts = await _context.Parts
                .Where(p => p.Department == department && !p.IsDeleted)
                .OrderBy(p => p.PartNumber)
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
                    ImageFileName = p.ImageFileName
                })
                .ToListAsync();

            foreach (var part in parts)
            {
                if (part.CurrentQty <= part.MinimumQty)
                {
                    part.NeedsOrdering = true;
                    part.Remark = part.CurrentQty <= 0 ? "OUT OF STOCK" : "ORDER IMMEDIATELY";
                }
                else
                {
                    part.NeedsOrdering = false;
                    part.Remark = "QTY is sufficient";
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("PartNumber,Description,CurrentQty,MinimumQty,Status,MachineName,Location,Supplier");
            Func<string, string> FormatCsvField = (data) =>
            {
                if (string.IsNullOrEmpty(data)) return "\"\"";
                return $"\"{data.Replace("\"", "\"\"")}\"";
            };

            foreach (var part in parts)
            {
                var line = string.Join(",",
                  FormatCsvField(part.PartNumber),
                  FormatCsvField(part.Description),
                  part.CurrentQty,
                  part.MinimumQty,
                  FormatCsvField(part.Remark),
                  FormatCsvField(part.MachineName),
                  FormatCsvField(part.Location),
                  FormatCsvField(part.Supplier)
                );
                sb.AppendLine(line);
            }

            string fileName = $"Inventory_{department.ToString()}_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", fileName);
        }

    }
}
