using ConsultEase.Data;
using ConsultEase.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Auth
{
    public class AdminAuthService : IAdminAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordSecurityService _passwordSecurity;
        private readonly ILoginLockoutService _loginLockout;

        public AdminAuthService(
            ApplicationDbContext context,
            IPasswordSecurityService passwordSecurity,
            ILoginLockoutService loginLockout)
        {
            _context = context;
            _passwordSecurity = passwordSecurity;
            _loginLockout = loginLockout;
        }

        public async Task<AuthOperationResult> AuthenticateAsync(AdminLoginViewModel model)
        {
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(model.Email);
            const string scope = "Admin";

            var lockout = _loginLockout.CheckLockout(scope, normalizedEmail);
            if (lockout.IsLockedOut)
            {
                int minutes = Math.Max(1, (int)Math.Ceiling(lockout.Remaining.TotalMinutes));
                return AuthOperationResult.Failure(
                    $"Too many failed sign-in attempts. Try again in {minutes} minute(s).");
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.UserEmail.ToLower() == normalizedEmail &&
                    u.Role != null &&
                    u.Role.RoleType == "Admin");

            if (user is null)
            {
                var updated = _loginLockout.RecordFailure(scope, normalizedEmail);
                if (updated.IsLockedOut)
                {
                    int minutes = Math.Max(1, (int)Math.Ceiling(updated.Remaining.TotalMinutes));
                    return AuthOperationResult.Failure(
                        $"Too many failed sign-in attempts. Try again in {minutes} minute(s).");
                }
                return AuthOperationResult.Failure("Invalid email or password.");
            }

            if (!user.UserIsActive)
            {
                return AuthOperationResult.Failure("This account has been deactivated.");
            }

            bool passwordValid = _passwordSecurity.VerifyPassword(user, model.Password);
            if (!passwordValid)
            {
                var updated = _loginLockout.RecordFailure(scope, normalizedEmail);
                if (updated.IsLockedOut)
                {
                    int minutes = Math.Max(1, (int)Math.Ceiling(updated.Remaining.TotalMinutes));
                    return AuthOperationResult.Failure(
                        $"Too many failed sign-in attempts. Try again in {minutes} minute(s).");
                }
                return AuthOperationResult.Failure("Invalid email or password.");
            }

            _loginLockout.ResetFailures(scope, normalizedEmail);
            return AuthOperationResult.Success(user);
        }
    }
}
