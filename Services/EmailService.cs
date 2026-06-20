using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace InvoiceManagement.API.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string htmlMessage);
        Task SendEmailWithAttachmentAsync(string toEmail, string subject, string htmlMessage, string attachmentName, byte[] attachmentBytes);
    }

    public class EmailService : IEmailService
    {
        public async Task SendEmailAsync(string toEmail, string subject, string htmlMessage)
        {
            var smtpHost = Environment.GetEnvironmentVariable("SMTP_HOST") ?? "smtp.gmail.com";
            var smtpPortStr = Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587";
            var smtpUser = Environment.GetEnvironmentVariable("SMTP_USER") ?? "your_email@gmail.com";
            var smtpPass = Environment.GetEnvironmentVariable("SMTP_PASS") ?? "your_app_password";

            int.TryParse(smtpPortStr, out int smtpPort);
            if (smtpPort == 0) smtpPort = 587;

            // If user hasn't configured it, print to console as fallback
            if (smtpUser == "your_email@gmail.com")
            {
                Console.WriteLine("\n[EMAIL MOCK] SMTP Not Configured. Email output:");
                Console.WriteLine($"To: {toEmail}");
                Console.WriteLine($"Subject: {subject}");
                Console.WriteLine($"Body: {htmlMessage}\n");
                return;
            }

            try
            {
                using var client = new SmtpClient(smtpHost, smtpPort)
                {
                    Credentials = new NetworkCredential(smtpUser, smtpPass),
                    EnableSsl = true
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(smtpUser, "Invoice Management System"),
                    Subject = subject,
                    Body = htmlMessage,
                    IsBodyHtml = true,
                };
                
                mailMessage.To.Add(toEmail);

                await client.SendMailAsync(mailMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SMTP ERROR] Failed to send email: {ex.Message}");
                // In production, we might want to log this or throw
            }
        }

        public async Task SendEmailWithAttachmentAsync(string toEmail, string subject, string htmlMessage, string attachmentName, byte[] attachmentBytes)
        {
            var smtpHost = Environment.GetEnvironmentVariable("SMTP_HOST") ?? "smtp.gmail.com";
            var smtpPortStr = Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587";
            var smtpUser = Environment.GetEnvironmentVariable("SMTP_USER") ?? "your_email@gmail.com";
            var smtpPass = Environment.GetEnvironmentVariable("SMTP_PASS") ?? "your_app_password";

            int.TryParse(smtpPortStr, out int smtpPort);
            if (smtpPort == 0) smtpPort = 587;

            // If user hasn't configured it, print to console as fallback
            if (smtpUser == "your_email@gmail.com")
            {
                Console.WriteLine("\n[EMAIL MOCK] SMTP Not Configured. Email output (With Attachment):");
                Console.WriteLine($"To: {toEmail}");
                Console.WriteLine($"Subject: {subject}");
                Console.WriteLine($"Attachment: {attachmentName} ({attachmentBytes.Length} bytes)");
                return;
            }

            try
            {
                using var client = new SmtpClient(smtpHost, smtpPort)
                {
                    Credentials = new NetworkCredential(smtpUser, smtpPass),
                    EnableSsl = true
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(smtpUser, "Invoice Management System"),
                    Subject = subject,
                    Body = htmlMessage,
                    IsBodyHtml = true,
                };
                
                mailMessage.To.Add(toEmail);

                // Attach the PDF file
                using var memoryStream = new System.IO.MemoryStream(attachmentBytes);
                var attachment = new Attachment(memoryStream, attachmentName, "application/pdf");
                mailMessage.Attachments.Add(attachment);

                await client.SendMailAsync(mailMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SMTP ERROR] Failed to send email with attachment: {ex.Message}");
            }
        }
    }
}
