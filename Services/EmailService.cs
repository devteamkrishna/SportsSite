using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using SportsSite.IServices;

namespace SportsSite.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;
        private readonly string _apiKey;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _apiKey = _configuration["SendGrid:ApiKey"] ?? throw new InvalidOperationException("SendGrid:ApiKey is not configured");
            _fromEmail = _configuration["SendGrid:FromEmail"] ?? throw new InvalidOperationException("SendGrid:FromEmail is not configured");
            _fromName = _configuration["SendGrid:FromName"] ?? "Sports Site";
        }

        public async Task<bool> SendEmailAsync(string toEmail, string toName, string subject, string htmlContent, string plainTextContent = null)
        {
            try
            {
                var client = new SendGridClient(_apiKey);
                var from = new EmailAddress(_fromEmail, _fromName);
                var to = new EmailAddress(toEmail, toName);
                var msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent ?? htmlContent, htmlContent);
                
                var response = await client.SendEmailAsync(msg);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Email sent successfully to {Email}", toEmail);
                    return true;
                }
                else
                {
                    var body = await response.Body.ReadAsStringAsync();
                    _logger.LogError("Failed to send email to {Email}. Status: {Status}, Body: {Body}", toEmail, response.StatusCode, body);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email to {Email}", toEmail);
                return false;
            }
        }

        public async Task<bool> SendWelcomeEmailAsync(string toEmail, string toName)
        {
            var subject = "Welcome to Sports Site!";
            var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .button {{ display: inline-block; padding: 12px 30px; background: #667eea; color: white; text-decoration: none; border-radius: 5px; margin-top: 20px; }}
        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Welcome to Sports Site!</h1>
        </div>
        <div class=""content"">
            <p>Hello {toName},</p>
            <p>Thank you for registering with Sports Site! We're excited to have you as part of our community.</p>
            <p>Your account has been successfully created. You can now:</p>
            <ul>
                <li>Browse our wide selection of sports products</li>
                <li>Add items to your wishlist</li>
                <li>Track your orders</li>
                <li>Manage your account settings</li>
            </ul>
            <p>
                <a href=""{_configuration["Umbraco:CMS:WebRouting:UmbracoApplicationUrl"]}account/member-dashboard"" class=""button"">Go to Dashboard</a>
            </p>
            <p>If you have any questions, feel free to contact our support team.</p>
            <p>Best regards,<br/>The Sports Site Team</p>
        </div>
        <div class=""footer"">
            <p>This is an automated email. Please do not reply to this message.</p>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlContent);
        }

        public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string toName, string resetLink)
        {
            var subject = "Reset Your Password - Sports Site";
            var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .button {{ display: inline-block; padding: 12px 30px; background: #667eea; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
        .warning {{ background: #fff3cd; border-left: 4px solid #ffc107; padding: 15px; margin: 20px 0; }}
        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Password Reset Request</h1>
        </div>
        <div class=""content"">
            <p>Hello {toName},</p>
            <p>We received a request to reset your password for your Sports Site account.</p>
            <p>Click the button below to reset your password:</p>
            <p style=""text-align: center;"">
                <a href=""{resetLink}"" class=""button"">Reset Password</a>
            </p>
            <p>Or copy and paste this link into your browser:</p>
            <p style=""word-break: break-all; color: #667eea;"">{resetLink}</p>
            <div class=""warning"">
                <strong>⚠️ Security Notice:</strong> This link will expire in 24 hours. If you didn't request a password reset, please ignore this email or contact our support team.
            </div>
            <p>Best regards,<br/>The Sports Site Team</p>
        </div>
        <div class=""footer"">
            <p>This is an automated email. Please do not reply to this message.</p>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlContent);
        }

        public async Task<bool> SendPasswordResetConfirmationEmailAsync(string toEmail, string toName)
        {
            var subject = "Password Reset Successful - Sports Site";
            var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #28a745 0%, #20c997 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .success {{ background: #d4edda; border-left: 4px solid #28a745; padding: 15px; margin: 20px 0; }}
        .button {{ display: inline-block; padding: 12px 30px; background: #28a745; color: white; text-decoration: none; border-radius: 5px; margin-top: 20px; }}
        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>✓ Password Reset Successful</h1>
        </div>
        <div class=""content"">
            <p>Hello {toName},</p>
            <div class=""success"">
                <strong>✓ Your password has been successfully reset!</strong>
            </div>
            <p>Your account password was changed on {DateTime.Now:MMMM dd, yyyy 'at' HH:mm} UTC.</p>
            <p>If you made this change, you can safely ignore this email.</p>
            <p>If you did NOT make this change, please contact our support team immediately to secure your account.</p>
            <p>
                <a href=""{_configuration["Umbraco:CMS:WebRouting:UmbracoApplicationUrl"]}account/login"" class=""button"">Login to Your Account</a>
            </p>
            <p>Best regards,<br/>The Sports Site Team</p>
        </div>
        <div class=""footer"">
            <p>This is an automated email. Please do not reply to this message.</p>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlContent);
        }
    }
}

