using CharterBackend.Models;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore.ChangeTracking.Internal;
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

        public async Task SendReservationEditedEmail(Korisnik user, string vessel, DateOnly? date)
        {
            if (user == null || date == null) return;
            string path = Path.Combine(Directory.GetCurrentDirectory(), "EmailTemplates", "ReservationEditedMail.html");

            string html = await File.ReadAllTextAsync(path);

            html = html.Replace("{{Ime}}", user.Ime);
            html = html.Replace("{{Prezime}}", user.Prezime);
            html = html.Replace("{{Plovilo}}", vessel);
            html = html.Replace("{{Vrijeme}}", date.Value.ToString());

            var message = new EmailMessage
            {
                From = "donotreply@charterly.site",
                Subject = "Potvrda promjene rezervacije",
                HtmlBody = html
            };

            message.To.Add(user.Mail);
            await resend.EmailSendAsync(message);
            return;
        }

        public async Task SendReservationMadeEmail(Korisnik user, string vessel, DateOnly? date)
        {
            if (user == null || vessel == null || date == null) return;
            string path = Path.Combine(Directory.GetCurrentDirectory(), "EmailTemplates", "ReservationMadeMail.html");

            string html = await File.ReadAllTextAsync(path);

            html = html.Replace("{{Ime}}", user.Ime);
            html = html.Replace("{{Prezime}}", user.Prezime);
            html = html.Replace("{{Plovilo}}", vessel);
            html = html.Replace("{{Vrijeme}}", date.Value.ToString());

            var message = new EmailMessage
            {
                From = "donotreply@charterly.site",
                Subject = "Potvrda rezervacije",
                HtmlBody = html
            };

            message.To.Add(user.Mail);
            await resend.EmailSendAsync(message);
            return;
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
