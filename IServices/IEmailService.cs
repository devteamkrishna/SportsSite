namespace SportsSite.IServices
{
    public interface IEmailService
    {
        Task<bool> SendEmailAsync(string toEmail, string toName, string subject, string htmlContent, string plainTextContent = null);
        Task<bool> SendWelcomeEmailAsync(string toEmail, string toName);
        Task<bool> SendPasswordResetEmailAsync(string toEmail, string toName, string resetLink);
        Task<bool> SendPasswordResetConfirmationEmailAsync(string toEmail, string toName);
    }
}

