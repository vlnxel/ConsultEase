using ConsultEase.Data;
using ConsultEase.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Auth
{
    public class ProfessorAuthService : IProfessorAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordSecurityService _passwordSecurity;

        public ProfessorAuthService(
            ApplicationDbContext context,
            IPasswordSecurityService passwordSecurity)
        {
            _context = context;
            _passwordSecurity = passwordSecurity;
        }

        public async Task<AuthOperationResult> AuthenticateAsync(ProfessorLoginViewModel model)
        {
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(model.Email);

            if (!UniversityEmailPolicy.IsValidProfessorEmail(normalizedEmail))
            {
                return AuthOperationResult.Failure(
                    $"Use your {UniversityEmailPolicy.ProfessorEmailDomain} faculty email address.",
                    nameof(ProfessorLoginViewModel.Email));
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.UserEmail.ToLower() == normalizedEmail &&
                    u.Role != null &&
                    u.Role.RoleType == "Professor");

            if (user is null)
            {
                return AuthOperationResult.Failure("Invalid email or password.");
            }

            bool hasProfessorProfile = await _context.Professors
                .AsNoTracking()
                .AnyAsync(p => p.UserId == user.UserId);

            if (!hasProfessorProfile)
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

        public async Task<AuthOperationResult> ChangePasswordAsync(ChangePasswordViewModel model)
        {
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(model.Email);

            if (!UniversityEmailPolicy.IsValidProfessorEmail(normalizedEmail))
            {
                return AuthOperationResult.Failure(
                    $"Use your {UniversityEmailPolicy.ProfessorEmailDomain} faculty email address.",
                    nameof(ChangePasswordViewModel.Email));
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.UserEmail.ToLower() == normalizedEmail &&
                    u.Role != null &&
                    u.Role.RoleType == "Professor");

            if (user is null)
            {
                return AuthOperationResult.Failure("Invalid email or current password.");
            }

            bool hasProfessorProfile = await _context.Professors
                .AsNoTracking()
                .AnyAsync(p => p.UserId == user.UserId);

            if (!hasProfessorProfile)
            {
                return AuthOperationResult.Failure("Invalid email or current password.");
            }

            if (!user.UserIsActive)
            {
                return AuthOperationResult.Failure("This account has been deactivated.");
            }

            if (!_passwordSecurity.VerifyPassword(user, model.CurrentPassword))
            {
                return AuthOperationResult.Failure(
                    "Invalid email or current password.",
                    nameof(ChangePasswordViewModel.CurrentPassword));
            }

            if (!StrongPasswordPolicy.IsStrongPassword(model.NewPassword))
            {
                return AuthOperationResult.Failure(
                    StrongPasswordPolicy.RequirementMessage,
                    nameof(ChangePasswordViewModel.NewPassword));
            }

            if (_passwordSecurity.VerifyPassword(user, model.NewPassword))
            {
                return AuthOperationResult.Failure(
                    "New password cannot be the same as your current password.",
                    nameof(ChangePasswordViewModel.NewPassword));
            }

            user.UserPassword = _passwordSecurity.HashPassword(user, model.NewPassword);
            await _context.SaveChangesAsync();

            return AuthOperationResult.Success(user);
        }
    }
}
