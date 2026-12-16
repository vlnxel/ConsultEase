using System.Security.Cryptography;
using System.Text;
using ConsultEase.Data;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Auth
{
    public sealed record ForgotPasswordResult(
        bool Succeeded,
        string Message,
        string? PreviewResetUrl = null);

    public sealed record ResetPasswordResult(
        bool Succeeded,
        string? ErrorMessage,
        string? FieldName = null);

    public interface IPasswordResetService
    {
        Task<ForgotPasswordResult> RequestResetAsync(
            string email,
            Func<string, string> resetUrlFactory,
            TimeSpan tokenLifetime);

        Task<bool> IsTokenValidAsync(string token);

        Task<ResetPasswordResult> ResetPasswordAsync(string token, string newPassword);
    }

    public class PasswordResetService : IPasswordResetService
    {
        private const string VerifiedConfirmationMessage =
            "A password reset link has been generated for your account. Use the link below within 10 minutes to set a new password.";

        private const string UnverifiedEmailErrorMessage =
            "Unable to verify this student email address. Please check your entry and try again.";

        private readonly ApplicationDbContext _context;
        private readonly IPasswordResetTokenService _tokenService;
        private readonly IPasswordSecurityService _passwordSecurityService;
        private readonly IResetLinkSender _resetLinkSender;

        public PasswordResetService(
            ApplicationDbContext context,
            IPasswordResetTokenService tokenService,
            IPasswordSecurityService passwordSecurityService,
            IResetLinkSender resetLinkSender)
        {
            _context = context;
            _tokenService = tokenService;
            _passwordSecurityService = passwordSecurityService;
            _resetLinkSender = resetLinkSender;
        }

        public async Task<ForgotPasswordResult> RequestResetAsync(
            string email,
            Func<string, string> resetUrlFactory,
            TimeSpan tokenLifetime)
        {
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(email);

            if (!UniversityEmailPolicy.IsValidStudentEmail(normalizedEmail))
            {
                return new ForgotPasswordResult(false, UnverifiedEmailErrorMessage);
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.UserEmail.ToLower() == normalizedEmail &&
                    u.UserIsActive &&
                    u.Role != null &&
                    u.Role.RoleType == "Student");

            if (user is null)
            {
                return new ForgotPasswordResult(false, UnverifiedEmailErrorMessage);
            }

            string token = _tokenService.CreateToken(user, tokenLifetime);
            string resetUrl = resetUrlFactory(token);
            string? previewUrl = await _resetLinkSender.SendResetLinkAsync(user.UserEmail, resetUrl);

            return new ForgotPasswordResult(true, VerifiedConfirmationMessage, previewUrl);
        }

        public async Task<bool> IsTokenValidAsync(string token)
        {
            var payload = _tokenService.ValidateAndReadToken(token);
            if (payload is null)
            {
                return false;
            }

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == payload.UserId);

            if (user is null || !user.UserIsActive)
            {
                return false;
            }

            return FixedTimeEqualsHex(
                ComputePasswordFingerprint(user.UserPassword),
                payload.PasswordFingerprint);
        }

        public async Task<ResetPasswordResult> ResetPasswordAsync(string token, string newPassword)
        {
            var payload = _tokenService.ValidateAndReadToken(token);
            if (payload is null)
            {
                return new ResetPasswordResult(false, "This password reset link is invalid or has expired.");
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == payload.UserId);

            if (user is null || !user.UserIsActive)
            {
                return new ResetPasswordResult(false, "This password reset link is invalid or has expired.");
            }

            if (!FixedTimeEqualsHex(
                ComputePasswordFingerprint(user.UserPassword),
                payload.PasswordFingerprint))
            {
                return new ResetPasswordResult(false, "This password reset link has already been used.");
            }

            if (!StrongPasswordPolicy.IsStrongPassword(newPassword))
            {
                return new ResetPasswordResult(false, StrongPasswordPolicy.RequirementMessage, "NewPassword");
            }

            if (_passwordSecurityService.VerifyPassword(user, newPassword))
            {
                return new ResetPasswordResult(false, "New password cannot be the same as your current password.", "NewPassword");
            }

            user.UserPassword = _passwordSecurityService.HashPassword(user, newPassword);
            await _context.SaveChangesAsync();

            return new ResetPasswordResult(true, null);
        }

        private static string ComputePasswordFingerprint(string passwordHash)
        {
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash));
            return Convert.ToHexString(hashBytes)[..16];
        }

        private static bool FixedTimeEqualsHex(string left, string right)
        {
            byte[] leftBytes = Encoding.UTF8.GetBytes(left);
            byte[] rightBytes = Encoding.UTF8.GetBytes(right);
            return leftBytes.Length == rightBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
        }
    }
}
