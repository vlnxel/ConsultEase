using ConsultEase.Data;
using ConsultEase.Models.Accounts;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Admin;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Auth
{
    public class StudentAuthService : IStudentAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordSecurityService _passwordSecurity;
        private readonly IStudentSectionLookupService _sectionLookup;
        private readonly IAdminDashboardNotifier _dashboardNotifier;
        private readonly ILoginLockoutService _loginLockout;

        public StudentAuthService(
            ApplicationDbContext context,
            IPasswordSecurityService passwordSecurity,
            IStudentSectionLookupService sectionLookup,
            IAdminDashboardNotifier dashboardNotifier,
            ILoginLockoutService loginLockout)
        {
            _context = context;
            _passwordSecurity = passwordSecurity;
            _sectionLookup = sectionLookup;
            _dashboardNotifier = dashboardNotifier;
            _loginLockout = loginLockout;
        }

        public async Task<AuthOperationResult> RegisterAsync(StudentRegisterViewModel model)
        {
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(model.Email);
            string normalizedStudentNumber = StudentNumberPolicy.Normalize(model.StudentNumber);
            string firstName = PersonNamePolicy.Normalize(model.FirstName);
            string normalizedMiddle = PersonNamePolicy.Normalize(model.MiddleName);
            string? middleName = string.IsNullOrEmpty(normalizedMiddle) ? null : normalizedMiddle;
            string lastName = PersonNamePolicy.Normalize(model.LastName);

            if (!PersonNamePolicy.IsValidRequired(firstName))
            {
                return AuthOperationResult.Failure(
                    PersonNamePolicy.RequirementMessage,
                    nameof(StudentRegisterViewModel.FirstName));
            }

            if (!PersonNamePolicy.IsValidOptional(middleName))
            {
                return AuthOperationResult.Failure(
                    PersonNamePolicy.RequirementMessage,
                    nameof(StudentRegisterViewModel.MiddleName));
            }

            if (!PersonNamePolicy.IsValidRequired(lastName))
            {
                return AuthOperationResult.Failure(
                    PersonNamePolicy.RequirementMessage,
                    nameof(StudentRegisterViewModel.LastName));
            }

            if (!StudentNumberPolicy.IsValid(normalizedStudentNumber))
            {
                return AuthOperationResult.Failure(
                    StudentNumberPolicy.RequirementMessage,
                    nameof(StudentRegisterViewModel.StudentNumber));
            }

            if (!UniversityEmailPolicy.IsValidStudentEmail(normalizedEmail))
            {
                return AuthOperationResult.Failure(
                    $"Use your {UniversityEmailPolicy.StudentEmailDomain} student email address.",
                    nameof(StudentRegisterViewModel.Email));
            }

            if (!StrongPasswordPolicy.IsStrongPassword(model.Password))
            {
                return AuthOperationResult.Failure(
                    StrongPasswordPolicy.RequirementMessage,
                    nameof(StudentRegisterViewModel.Password));
            }

            bool emailExists = await _context.Users
                .AnyAsync(u => u.UserEmail.ToLower() == normalizedEmail);
            if (emailExists)
            {
                return AuthOperationResult.Failure(
                    "An account with this email already exists.",
                    nameof(StudentRegisterViewModel.Email));
            }

            bool studentNumberExists = await _context.Students
                .AnyAsync(s => s.StudentNumber.ToUpper() == normalizedStudentNumber);
            if (studentNumberExists)
            {
                return AuthOperationResult.Failure(
                    "This student number is already registered.",
                    nameof(StudentRegisterViewModel.StudentNumber));
            }

            int? sectionId = await _sectionLookup.ResolveValidSectionIdAsync(model.SectionName);
            if (sectionId is null)
            {
                return AuthOperationResult.Failure(
                    "Select a valid CCIS section from the suggested list.",
                    nameof(StudentRegisterViewModel.SectionName));
            }

            var studentRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleType == "Student");
            if (studentRole is null)
            {
                return AuthOperationResult.Failure(
                    "Student role configuration is missing. Contact the administrator.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var user = new User
            {
                RoleId = studentRole.RoleId,
                UserEmail = normalizedEmail,
                UserFirstName = firstName,
                UserMiddleName = middleName,
                UserLastName = lastName,
                UserIsVerified = true,
                UserIsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            user.UserPassword = _passwordSecurity.HashPassword(user, model.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var student = new ConsultEase.Models.Accounts.Student
            {
                UserId = user.UserId,
                SectionId = sectionId.Value,
                StudentNumber = normalizedStudentNumber
            };

            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            int totalStudents = await _context.Students
                .CountAsync(s => s.User != null && s.User.UserIsActive);
            await _dashboardNotifier.NotifyStudentCountUpdatedAsync(totalStudents);

            return AuthOperationResult.Success(user);
        }

        public async Task<AuthOperationResult> AuthenticateAsync(StudentLoginViewModel model)
        {
            string normalizedEmail = model.Email.Trim().ToLowerInvariant();
            const string scope = "Student";

            var lockout = _loginLockout.CheckLockout(scope, normalizedEmail);
            if (lockout.IsLockedOut)
            {
                int minutes = Math.Max(1, (int)Math.Ceiling(lockout.Remaining.TotalMinutes));
                return AuthOperationResult.Failure(
                    $"Too many failed sign-in attempts. Try again in {minutes} minute(s).");
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserEmail.ToLower() == normalizedEmail);

            if (user is null || user.Role?.RoleType != "Student")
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
