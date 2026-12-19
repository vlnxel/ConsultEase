using ConsultEase.Models.Accounts;
using ConsultEase.Services.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ConsultEase.Data
{
    public class DbSeeder : IDbSeeder
    {
        private const string DefaultSeedAdminEmail = "mericvinz@pup.edu.ph";

        private readonly ApplicationDbContext _context;
        private readonly IPasswordSecurityService _passwordSecurity;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DbSeeder> _logger;

        public DbSeeder(
            ApplicationDbContext context,
            IPasswordSecurityService passwordSecurity,
            IConfiguration configuration,
            ILogger<DbSeeder> logger)
        {
            _context = context;
            _passwordSecurity = passwordSecurity;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            await SeedRolesAsync();
            await SeedStudentSectionsAsync();
            await SeedAdminAsync();
        }

        private async Task SeedRolesAsync()
        {
            string[] roles = ["Admin", "Professor", "Student"];

            foreach (var roleName in roles)
            {
                bool exists = await _context.Roles
                    .AnyAsync(r => r.RoleType == roleName);

                if (!exists)
                {
                    _context.Roles.Add(new Role { RoleType = roleName });
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task SeedStudentSectionsAsync()
        {
            string[] programs = ["BSCS", "BSIT"];
            int[] years = [1, 2, 3, 4];
            int[] blocks = [1, 2, 3];

            List<string> sections = [];

            foreach (var program in programs)
            {
                foreach (var year in years)
                {
                    foreach (var block in blocks)
                    {
                        sections.Add($"{program} {year}-{block}");
                    }
                }
            }

            sections.Add("Irregular");

            foreach (var sectionName in sections)
            {
                bool exists = await _context.StudentSections
                    .AnyAsync(s => s.SectionName == sectionName);

                if (!exists)
                {
                    _context.StudentSections.Add(new StudentSection { SectionName = sectionName });
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task SeedAdminAsync()
        {
            var adminRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleType == "Admin");

            if (adminRole is null)
            {
                return;
            }

            var candidates = new List<(string Email, string FirstName, string LastName, string? Password)>();

            // Keep existing single-admin config fallback if no Admin exists yet
            bool anyAdminExists = await _context.Users
                .AnyAsync(u => u.RoleId == adminRole.RoleId);

            if (!anyAdminExists)
            {
                string fallbackEmail = string.IsNullOrWhiteSpace(_configuration["SeedAdmin:Email"])
                    ? DefaultSeedAdminEmail
                    : _configuration["SeedAdmin:Email"]!.Trim();

                candidates.Add((fallbackEmail, "Meric Vinz", "Catungal", _configuration["SeedAdmin:Password"]));
            }

            // Add configured teammate/extra admins (idempotent by email)
            var extraAdmins = _configuration.GetSection("SeedAdmins").GetChildren();
            foreach (var section in extraAdmins)
            {
                string? email = section["Email"]?.Trim();
                string? password = section["Password"];
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    continue;
                }

                string fullName = (section["FullName"] ?? string.Empty).Trim();
                string firstName = fullName;
                string lastName = "Admin";

                int spaceIdx = fullName.LastIndexOf(' ');
                if (spaceIdx > 0)
                {
                    firstName = fullName[..spaceIdx].Trim();
                    lastName = fullName[(spaceIdx + 1)..].Trim();
                }

                candidates.Add((email, firstName, lastName, password));
            }

            bool addedAny = false;

            foreach (var candidate in candidates)
            {
                string normalizedEmail = candidate.Email.Trim().ToLowerInvariant();
                bool emailExists = await _context.Users
                    .AnyAsync(u => u.UserEmail.ToLower() == normalizedEmail);

                if (emailExists)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(candidate.Password))
                {
                    _logger.LogWarning(
                        "Skipping admin seed for {Email}: missing password in configuration.",
                        candidate.Email);
                    continue;
                }

                var adminUser = new User
                {
                    RoleId = adminRole.RoleId,
                    UserEmail = candidate.Email.Trim(),
                    UserFirstName = candidate.FirstName,
                    UserLastName = candidate.LastName,
                    UserIsVerified = true,
                    UserIsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                adminUser.UserPassword = _passwordSecurity.HashPassword(adminUser, candidate.Password);

                _context.Users.Add(adminUser);
                addedAny = true;
            }

            if (addedAny)
            {
                await _context.SaveChangesAsync();
            }
        }
    }
}
