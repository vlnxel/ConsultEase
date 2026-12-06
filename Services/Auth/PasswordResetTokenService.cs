using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ConsultEase.Models.Accounts;
using Microsoft.AspNetCore.DataProtection;

namespace ConsultEase.Services.Auth
{
    public class PasswordResetTokenService : IPasswordResetTokenService
    {
        private const string Purpose = "ConsultEase.PasswordReset.v1";
        private readonly ITimeLimitedDataProtector _protector;

        public PasswordResetTokenService(IDataProtectionProvider dataProtectionProvider)
        {
            _protector = dataProtectionProvider
                .CreateProtector(Purpose)
                .ToTimeLimitedDataProtector();
        }

        public string CreateToken(User user, TimeSpan lifetime)
        {
            var payload = new PasswordResetTokenPayload(
                user.UserId,
                user.UserEmail,
                ComputePasswordFingerprint(user.UserPassword));

            string json = JsonSerializer.Serialize(payload);
            byte[] protectedBytes = _protector.Protect(Encoding.UTF8.GetBytes(json), DateTimeOffset.UtcNow.Add(lifetime));
            return Convert.ToBase64String(protectedBytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        public PasswordResetTokenPayload? ValidateAndReadToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            try
            {
                string base64 = token.Replace('-', '+').Replace('_', '/');
                switch (base64.Length % 4)
                {
                    case 2: base64 += "=="; break;
                    case 3: base64 += "="; break;
                }

                byte[] protectedBytes = Convert.FromBase64String(base64);
                byte[] plainBytes = _protector.Unprotect(protectedBytes, out _);
                string json = Encoding.UTF8.GetString(plainBytes);
                return JsonSerializer.Deserialize<PasswordResetTokenPayload>(json);
            }
            catch
            {
                return null;
            }
        }

        private static string ComputePasswordFingerprint(string passwordHash)
        {
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash));
            return Convert.ToHexString(hashBytes)[..16];
        }
    }
}
