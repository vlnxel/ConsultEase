using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ConsultEase.Data;
using ConsultEase.Models.Accounts;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Auth;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Admin
{
    public class AdminFacultyService : IAdminFacultyService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordSecurityService _passwordSecurity;
        private readonly IAdminDashboardNotifier _notifier;
        private readonly IAdminAcademicService _academicService;

        public AdminFacultyService(
            ApplicationDbContext context,
            IPasswordSecurityService passwordSecurity,
            IAdminDashboardNotifier notifier,
            IAdminAcademicService academicService)
        {
            _context = context;
            _passwordSecurity = passwordSecurity;
            _notifier = notifier;
            _academicService = academicService;
        }

        public async Task<AuthOperationResult> ProvisionProfessorAsync(ProvisionProfessorInputModel input)
        {
            string facultyNumber = (input.FacultyNumber ?? string.Empty).Trim().ToUpperInvariant();
            string firstName = (input.FirstName ?? string.Empty).Trim();
            string? middleName = string.IsNullOrWhiteSpace(input.MiddleName) ? null : input.MiddleName.Trim();
            string lastName = (input.LastName ?? string.Empty).Trim();
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(input.Email);

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName))
            {
                return AuthOperationResult.Failure("First name and last name are required.");
            }

            if (string.IsNullOrWhiteSpace(facultyNumber))
            {
                int year = DateTime.UtcNow.Year;
                string prefix = $"FAC-{year}-";

                var existingCodes = await _context.Professors
                    .AsNoTracking()
                    .Where(p => p.FacultyNumber.ToUpper().StartsWith(prefix))
                    .Select(p => p.FacultyNumber)
                    .ToListAsync();

                int maxSeq = 0;
                foreach (var code in existingCodes)
                {
                    var trimmed = code.Trim().ToUpperInvariant();
                    if (trimmed.StartsWith(prefix) && trimmed.Length > prefix.Length)
                    {
                        var suffix = trimmed[prefix.Length..];
                        if (int.TryParse(suffix, out int seq) && seq > maxSeq)
                        {
                            maxSeq = seq;
                        }
                    }
                }

                do
                {
                    maxSeq++;
                    facultyNumber = $"{prefix}{maxSeq:D4}";
                }
                while (await _context.Professors.AnyAsync(p => p.FacultyNumber.ToUpper() == facultyNumber));
            }

            if (!IsStrictPupFacultyEmail(normalizedEmail))
            {
                return AuthOperationResult.Failure("Professor email must be a valid @pup.edu.ph address.");
            }

            if (!DoesEmailMatchFacultyName(normalizedEmail, firstName, lastName))
            {
                return AuthOperationResult.Failure("Professor email must match the faculty member's name (e.g., e.santos@pup.edu.ph).");
            }

            if (!StrongPasswordPolicy.IsStrongPassword(input.TemporaryPassword))
            {
                return AuthOperationResult.Failure(StrongPasswordPolicy.RequirementMessage);
            }

            var courseIds = input.CourseIds ?? new List<int>();
            var sectionIds = input.SectionIds ?? new List<int>();

            var loadValidation = await _academicService.ValidateLoadSelectionAsync(courseIds, sectionIds);
            if (!loadValidation.Succeeded)
            {
                return loadValidation;
            }

            bool emailExists = await _context.Users
                .AnyAsync(u => u.UserEmail.ToLower() == normalizedEmail);
            if (emailExists)
            {
                return AuthOperationResult.Failure("An account with that email address already exists.");
            }

            bool facultyIdExists = await _context.Professors
                .AnyAsync(p => p.FacultyNumber.ToUpper() == facultyNumber);
            if (facultyIdExists)
            {
                return AuthOperationResult.Failure($"Faculty ID {facultyNumber} is already assigned.");
            }

            var professorRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleType == "Professor");
            if (professorRole is null)
            {
                return AuthOperationResult.Failure("Professor role is missing in database.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var user = new User
            {
                RoleId = professorRole.RoleId,
                UserEmail = normalizedEmail,
                UserFirstName = firstName,
                UserMiddleName = middleName,
                UserLastName = lastName,
                UserIsVerified = true,
                UserIsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            user.UserPassword = _passwordSecurity.HashPassword(user, input.TemporaryPassword);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var professor = new Professor
            {
                UserId = user.UserId,
                FacultyNumber = facultyNumber,
                IsVerified = true
            };

            _context.Professors.Add(professor);
            await _context.SaveChangesAsync();

            var assignResult = await _academicService.AssignProfessorLoadsAsync(
                professor.ProfessorId,
                courseIds,
                sectionIds);
            if (!assignResult.Succeeded)
            {
                await transaction.RollbackAsync();
                return assignResult;
            }

            await transaction.CommitAsync();
            return AuthOperationResult.Success(user);
        }

        public async Task<AuthOperationResult> VerifyProfessorAsync(int professorId)
        {
            var professor = await _context.Professors
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProfessorId == professorId);

            if (professor?.User is null)
            {
                return AuthOperationResult.Failure("Professor record not found.");
            }

            professor.IsVerified = true;
            professor.User.UserIsVerified = true;
            professor.User.UserIsActive = true;

            await _context.SaveChangesAsync();
            return AuthOperationResult.Success(professor.User);
        }

        public async Task<AuthOperationResult> DeclineProfessorAsync(int professorId)
        {
            var professor = await _context.Professors
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProfessorId == professorId);

            if (professor?.User is null)
            {
                return AuthOperationResult.Failure("Professor record not found.");
            }

            professor.IsVerified = false;
            professor.User.UserIsVerified = false;
            professor.User.UserIsActive = false;

            await _context.SaveChangesAsync();
            return AuthOperationResult.Success(professor.User);
        }

        public async Task<AuthOperationResult> SetProfessorActiveStatusAsync(int professorId, bool isActive)
        {
            var professor = await _context.Professors
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProfessorId == professorId);

            if (professor?.User is null)
            {
                return AuthOperationResult.Failure("Professor record not found.");
            }

            professor.User.UserIsActive = isActive;
            if (isActive && professor.IsVerified)
            {
                professor.User.UserIsVerified = true;
            }

            await _context.SaveChangesAsync();
            return AuthOperationResult.Success(professor.User);
        }

        public async Task<AuthOperationResult> UpdateProfessorDetailsAsync(EditProfessorInputModel input)
        {
            var professor = await _context.Professors
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProfessorId == input.ProfessorId);

            if (professor?.User is null)
            {
                return AuthOperationResult.Failure("Professor record not found.");
            }

            string facultyNumber = (input.FacultyNumber ?? string.Empty).Trim().ToUpperInvariant();
            string firstName = (input.FirstName ?? string.Empty).Trim();
            string? middleName = string.IsNullOrWhiteSpace(input.MiddleName) ? null : input.MiddleName.Trim();
            string lastName = (input.LastName ?? string.Empty).Trim();
            string normalizedEmail = UniversityEmailPolicy.NormalizeEmail(input.Email);

            if (string.IsNullOrWhiteSpace(facultyNumber) ||
                string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName))
            {
                return AuthOperationResult.Failure("Faculty ID, first name, and last name are required.");
            }

            if (!UniversityEmailPolicy.IsValidProfessorEmail(normalizedEmail))
            {
                return AuthOperationResult.Failure("Professor email must end with @pup.edu.ph.");
            }

            bool duplicateEmail = await _context.Users
                .AnyAsync(u => u.UserId != professor.UserId && u.UserEmail.ToLower() == normalizedEmail);
            if (duplicateEmail)
            {
                return AuthOperationResult.Failure("Another account is already using that email address.");
            }

            bool duplicateFacultyId = await _context.Professors
                .AnyAsync(p => p.ProfessorId != professor.ProfessorId && p.FacultyNumber.ToUpper() == facultyNumber);
            if (duplicateFacultyId)
            {
                return AuthOperationResult.Failure($"Faculty ID {facultyNumber} is already assigned to another professor.");
            }

            professor.FacultyNumber = facultyNumber;
            professor.User.UserFirstName = firstName;
            professor.User.UserMiddleName = middleName;
            professor.User.UserLastName = lastName;
            professor.User.UserEmail = normalizedEmail;

            await _context.SaveChangesAsync();
            return AuthOperationResult.Success(professor.User);
        }

        public async Task<AuthOperationResult> SetStudentActiveStatusAsync(int studentId, bool isActive)
        {
            var student = await _context.Students
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student?.User is null)
            {
                return AuthOperationResult.Failure("Student record not found.");
            }

            student.User.UserIsActive = isActive;
            await _context.SaveChangesAsync();

            int activeStudents = await _context.Students
                .CountAsync(s => s.User != null && s.User.UserIsActive);
            await _notifier.NotifyStudentCountUpdatedAsync(activeStudents);

            return AuthOperationResult.Success(student.User);
        }

        public async Task<AuthOperationResult> ResetProfessorPasswordAsync(ResetProfessorPasswordInputModel input)
        {
            var professor = await _context.Professors
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProfessorId == input.ProfessorId);

            if (professor?.User is null)
            {
                return AuthOperationResult.Failure("Professor record not found.");
            }

            if (!StrongPasswordPolicy.IsStrongPassword(input.NewTemporaryPassword))
            {
                return AuthOperationResult.Failure(StrongPasswordPolicy.RequirementMessage);
            }

            professor.User.UserPassword = _passwordSecurity.HashPassword(professor.User, input.NewTemporaryPassword);
            await _context.SaveChangesAsync();

            return AuthOperationResult.Success(professor.User);
        }
            private static bool IsStrictPupFacultyEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email) || !UniversityEmailPolicy.IsValidProfessorEmail(email))
            {
                return false;
            }

            int atIndex = email.IndexOf('@');
            if (atIndex <= 0)
            {
                return false;
            }

            string localPart = email[..atIndex];
            string domainPart = email[(atIndex + 1)..];
            if (!string.Equals(domainPart, "pup.edu.ph", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return Regex.IsMatch(localPart, @"^[a-z0-9]+(?:[._-][a-z0-9]+)*$");
        }

        private static bool DoesEmailMatchFacultyName(string email, string firstName, string lastName)
        {
            int atIndex = email.IndexOf('@');
            if (atIndex <= 0)
            {
                return false;
            }

            string localAlpha = Regex.Replace(email[..atIndex].ToLowerInvariant(), @"[^a-z]", "");
            string normLast = NormalizeNameLetters(lastName);
            string normFirst = NormalizeNameLetters(firstName);

            if (string.IsNullOrEmpty(normLast) || string.IsNullOrEmpty(normFirst))
            {
                return false;
            }

            if (localAlpha.Contains(normLast, StringComparison.Ordinal))
            {
                return true;
            }

            string initialsAndLast = $"{normFirst[0]}{normLast}";
            return localAlpha.Contains(initialsAndLast, StringComparison.Ordinal);
        }

        private static string NormalizeNameLetters(string raw)
        {
            string decomposed = raw.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (char ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark && char.IsLetter(ch))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }
            return sb.ToString();
        }
}
}
