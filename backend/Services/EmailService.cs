using CharterBackend.Services.Interfaces;
using Resend;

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
                From = "Charterly <onboarding@resend.dev>",
                Subject = subject,
                HtmlBody = content
            };

            message.To.Add(to);
            await resend.EmailSendAsync(message);
            return true;
        }
    
    }
}
