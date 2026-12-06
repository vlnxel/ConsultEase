using ConsultEase.Data;
using ConsultEase.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Auth
{
    public class AdminAuthService : IAdminAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordSecurityService _passwordSecurity;

        public AdminAuthService(
            ApplicationDbContext context,
            IPasswordSecurityService passwordSecurity)
        {
            _context = context;
            _passwordSecurity = passwordSecurity;
        }

        public async Task<AuthOperationResult> AuthenticateAsync(AdminLoginViewModel model)
        {
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(model.Email);

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.UserEmail.ToLower() == normalizedEmail &&
                    u.Role != null &&
                    u.Role.RoleType == "Admin");

            if (user is null)
            {
                return AuthOperationResult.Failure("Invalid email or password.");
            }

            if (!user.UserIsActive)
            {
                return AuthOperationResult.Failure("This account has been deactivated.");
            }

            bool passwordValid = _passwordSecurity.VerifyPassword(user, model.Password);
            if (!passwordValid)
            {
                return AuthOperationResult.Failure("Invalid email or password.");
            }

            return AuthOperationResult.Success(user);
        }
    }
}
