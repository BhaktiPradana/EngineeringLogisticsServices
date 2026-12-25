using System.Collections.Generic;
using System.Threading.Tasks;
using System.Net.Mail;

namespace EngineeringLogisticService.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(List<string> toEmails, string subject, string message, List<string> ccEmails = null, IEnumerable<Attachment> attachments = null);
    }
}
