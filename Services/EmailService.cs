using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Linq;

namespace EngineeringLogisticService.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(List<string> toEmails, string subject, string message, List<string> ccEmails = null, IEnumerable<Attachment> attachments = null)
        {
            var smtpSettings = _configuration.GetSection("SmtpSettings");
            var fromAddress = smtpSettings["FromAddress"];
            var fromName = smtpSettings["FromName"];
            using (var mailMessage = new MailMessage
            {
                From = new MailAddress(fromAddress, fromName),
                Subject = subject,
                Body = message,
                IsBodyHtml = true
            })
            {
                foreach (var email in toEmails)
                {
                    mailMessage.To.Add(email);
                }
                if (ccEmails != null && ccEmails.Any())
                {
                    foreach (var email in ccEmails)
                    {
                        mailMessage.CC.Add(email);
                    }
                }

                if (!string.IsNullOrEmpty(smtpSettings["BccAddress"]))
                {
                    mailMessage.Bcc.Add(smtpSettings["BccAddress"]);
                }
                if (attachments != null)
                {
                    foreach (var attachment in attachments)
                    {
                        mailMessage.Attachments.Add(attachment);
                    }
                }
                using (var smtpClient = new SmtpClient(smtpSettings["Server"], int.Parse(smtpSettings["Port"])))
                {
                    var username = smtpSettings["Username"];
                    if (!string.IsNullOrEmpty(username))
                    {
                        smtpClient.Credentials = new NetworkCredential(username, smtpSettings["Password"]);
                        smtpClient.EnableSsl = bool.Parse(smtpSettings["EnableSsl"]);
                    }

                    await smtpClient.SendMailAsync(mailMessage);
                }
            }
        }
    }
}
