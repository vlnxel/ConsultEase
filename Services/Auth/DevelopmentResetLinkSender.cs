using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ConsultEase.Services.Auth
{
    public class DevelopmentResetLinkSender : IResetLinkSender
    {
        private readonly ILogger<DevelopmentResetLinkSender> _logger;
        private readonly IHostEnvironment _environment;

        public DevelopmentResetLinkSender(
            ILogger<DevelopmentResetLinkSender> logger,
            IHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
        }

        public Task<string?> SendResetLinkAsync(string recipientEmail, string resetUrl)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogInformation(
                    "Password reset link generated for {Email}: {ResetUrl}",
                    recipientEmail,
                    resetUrl);
                return Task.FromResult<string?>(resetUrl);
            }

            _logger.LogInformation(
                "Password reset requested for {Email}; no external mail sender is configured.",
                recipientEmail);
            return Task.FromResult<string?>(null);
        }
    }
}
