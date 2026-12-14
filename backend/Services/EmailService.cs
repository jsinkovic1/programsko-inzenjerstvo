using CharterBackend.Models;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using Resend;
using System.Diagnostics;

namespace CharterBackend.Services
{
    public class EmailService: IEmailService
    {
        private readonly IResend resend;
        
        public EmailService(IResend resend)
        {
            this.resend = resend;
        }
        public async Task<bool> SendEmail(string to, string subject, string content)
        {
            var message = new EmailMessage
            {
                From = "donotreply@charterly.site",
                Subject = subject,
                HtmlBody = content
            };

            message.To.Add(to);
            await resend.EmailSendAsync(message);
            return true;
        }

        public async Task SendWelcomeEmail(Korisnik user)
        {
            if (user == null) return;
            string path = Path.Combine(Directory.GetCurrentDirectory(), "EmailTemplates", "WelcomeMail.html");

            string html = await File.ReadAllTextAsync(path);

            html = html.Replace("{{Ime}}", user.Ime);
            html = html.Replace("{{Prezime}}", user.Prezime);

            var message = new EmailMessage
            {
                From = "donotreply@charterly.site",
                Subject = "Dobrodošli u Charterly!",
                HtmlBody = html
            };

            message.To.Add(user.Mail);
            await resend.EmailSendAsync(message);
            return;
        }
    }
}
