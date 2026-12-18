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

            bool adminExists = await _context.Users
                .AnyAsync(u => u.RoleId == adminRole.RoleId);

            if (adminExists)
            {
                return;
            }

            string adminEmail = string.IsNullOrWhiteSpace(_configuration["SeedAdmin:Email"])
                ? DefaultSeedAdminEmail
                : _configuration["SeedAdmin:Email"]!.Trim();

            string? seedPassword = _configuration["SeedAdmin:Password"];
            if (string.IsNullOrWhiteSpace(seedPassword))
            {
                _logger.LogWarning(
                    "Skipping admin seed for {Email}: configure SeedAdmin:Password via user-secrets, environment variables, or configuration.",
                    adminEmail);
                return;
            }

            var adminUser = new User
            {
                RoleId = adminRole.RoleId,
                UserEmail = adminEmail,
                UserFirstName = "Meric Vinz",
                UserLastName = "Catungal",
                UserIsVerified = true,
                UserIsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            adminUser.UserPassword = _passwordSecurity.HashPassword(adminUser, seedPassword);

            _context.Users.Add(adminUser);
            await _context.SaveChangesAsync();
        }
    }
}
