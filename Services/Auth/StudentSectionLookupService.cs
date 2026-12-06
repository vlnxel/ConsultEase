using ConsultEase.Data;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Auth
{
    public class StudentSectionLookupService : IStudentSectionLookupService
    {
        private readonly ApplicationDbContext _context;

        public StudentSectionLookupService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<string>> GetSectionNamesAsync()
        {
            return await _context.StudentSections
                .AsNoTracking()
                .OrderBy(s => s.SectionName == "Irregular" ? 1 : 0)
                .ThenBy(s => s.SectionName)
                .Select(s => s.SectionName)
                .ToListAsync();
        }

        public async Task<int?> ResolveValidSectionIdAsync(string? sectionName)
        {
            string normalized = (sectionName ?? "").Trim();
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return null;
            }

            var section = await _context.StudentSections
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SectionName.ToLower() == normalized.ToLower());

            return section?.SectionId;
        }
    }
}
