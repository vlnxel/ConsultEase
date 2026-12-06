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

        public AdminFacultyService(
            ApplicationDbContext context,
            IPasswordSecurityService passwordSecurity)
        {
            _context = context;
            _passwordSecurity = passwordSecurity;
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

            if (!UniversityEmailPolicy.IsValidProfessorEmail(normalizedEmail))
            {
                return AuthOperationResult.Failure("Professor email must end with @pup.edu.ph.");
            }

            if (!StrongPasswordPolicy.IsStrongPassword(input.TemporaryPassword))
            {
                return AuthOperationResult.Failure(StrongPasswordPolicy.RequirementMessage);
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
    }
}
