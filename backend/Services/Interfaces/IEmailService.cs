using CharterBackend.Models;

namespace CharterBackend.Services.Interfaces
{
    public interface IEmailService
    {
        public Task<bool> SendEmail(string to, string subject, string content);
        public Task SendWelcomeEmail(Korisnik user);
    }
}
