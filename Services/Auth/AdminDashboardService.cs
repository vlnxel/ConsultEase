using ConsultEase.Data;
using ConsultEase.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Auth
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly ApplicationDbContext _context;

        public AdminDashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardViewModel> GetDashboardAsync(
            string adminName,
            string adminEmail,
            int adminUserId,
            string activeTab = "overview",
            string? search = null)
        {
            string normalizedTab = activeTab?.Trim().ToLowerInvariant() switch
            {
                "courses" => "courses",
                "subjects" => "subjects",
                "students" => "students",
                "faculty" => "faculty",
                "overview" => "overview",
                _ => "overview"
            };
            string term = (search ?? string.Empty).Trim();

            int verifiedProfs = await _context.Professors
                .CountAsync(p => p.IsVerified && p.User != null && p.User.UserIsActive);
            int pendingProfs = await _context.Professors
                .CountAsync(p => !p.IsVerified && p.User != null && p.User.UserIsActive);
            int totalStudents = await _context.Students
                .CountAsync(s => s.User != null && s.User.UserIsActive);
            int activeCourses = await _context.Courses
                .CountAsync(c => c.CourseIsActive);
            int blocksCount = await _context.StudentSections
                .CountAsync();

            int totalRatings = await _context.SystemRatings.CountAsync();
            double avgRating = totalRatings > 0
                ? await _context.SystemRatings.AverageAsync(r => (double)r.RatingScore)
                : 0.0;

            var profQuery = _context.Professors
                .Include(p => p.User)
                .Where(p => p.User != null)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(term))
            {
                string lower = term.ToLower();
                profQuery = profQuery.Where(p =>
                    p.FacultyNumber.ToLower().Contains(lower) ||
                    p.User!.UserFirstName.ToLower().Contains(lower) ||
                    p.User!.UserLastName.ToLower().Contains(lower) ||
                    p.User!.UserEmail.ToLower().Contains(lower));
            }

            var professors = await profQuery
                .OrderBy(p => p.IsVerified)
                .ThenByDescending(p => p.User!.UserIsActive)
                .ThenBy(p => p.User!.UserLastName)
                .Select(p => new AdminProfessorRowViewModel
                {
                    ProfessorId = p.ProfessorId,
                    UserId = p.UserId,
                    FacultyNumber = p.FacultyNumber,
                    FirstName = p.User!.UserFirstName,
                    MiddleName = p.User!.UserMiddleName,
                    LastName = p.User!.UserLastName,
                    FullName = p.User!.UserFirstName + " " + p.User!.UserLastName,
                    Email = p.User!.UserEmail,
                    IsVerified = p.IsVerified,
                    IsActive = p.User!.UserIsActive
                })
                .ToListAsync();

            var studentQuery = _context.Students
                .AsNoTracking()
                .Where(s => s.User != null);

            if (!string.IsNullOrWhiteSpace(term))
            {
                string lower = term.ToLower();
                studentQuery = studentQuery.Where(s =>
                    s.StudentNumber.ToLower().Contains(lower) ||
                    s.User!.UserFirstName.ToLower().Contains(lower) ||
                    s.User!.UserLastName.ToLower().Contains(lower) ||
                    s.User!.UserEmail.ToLower().Contains(lower) ||
                    (s.Section != null && s.Section.SectionName.ToLower().Contains(lower)));
            }

            var students = await studentQuery
                .OrderByDescending(s => s.User!.UserIsActive)
                .ThenBy(s => s.User!.UserLastName)
                .ThenBy(s => s.User!.UserFirstName)
                .Select(s => new AdminStudentRowViewModel
                {
                    StudentId = s.StudentId,
                    StudentNumber = s.StudentNumber,
                    FullName = string.IsNullOrWhiteSpace(s.User!.UserMiddleName)
                        ? $"{s.User!.UserFirstName} {s.User!.UserLastName}"
                        : $"{s.User!.UserFirstName} {char.ToUpperInvariant(s.User!.UserMiddleName.Trim()[0])}. {s.User!.UserLastName}",
                    Email = s.User!.UserEmail,
                    SectionName = s.Section != null ? s.Section.SectionName : "Unassigned",
                    IsVerified = s.User!.UserIsVerified,
                    IsActive = s.User!.UserIsActive,
                    CreatedAt = s.User!.CreatedAt
                })
                .ToListAsync();

            var courseQuery = _context.Courses.AsQueryable();
            if (!string.IsNullOrWhiteSpace(term))
            {
                string lower = term.ToLower();
                courseQuery = courseQuery.Where(c =>
                    c.CourseCode.ToLower().Contains(lower) ||
                    c.CourseName.ToLower().Contains(lower));
            }

            var courses = await courseQuery
                .OrderByDescending(c => c.CourseIsActive)
                .ThenBy(c => c.CourseCode)
                .Select(c => new AdminCourseRowViewModel
                {
                    CourseId = c.CourseId,
                    CourseCode = c.CourseCode,
                    CourseName = c.CourseName,
                    IsActive = c.CourseIsActive,
                    AssignedBlocksCount = _context.ProfessorCourses.Count(pc => pc.CourseId == c.CourseId)
                })
                .ToListAsync();

            var sections = await _context.StudentSections
                .OrderBy(s => s.SectionName)
                .Select(s => new AdminSectionItemViewModel
                {
                    SectionId = s.SectionId,
                    SectionName = s.SectionName
                })
                .ToListAsync();

            var assignments = await _context.ProfessorCourses
                .Include(pc => pc.Course)
                .Include(pc => pc.Professor)
                    .ThenInclude(p => p!.User)
                .Include(pc => pc.Section)
                .OrderBy(pc => pc.Course!.CourseCode)
                .ThenBy(pc => pc.Section!.SectionName)
                .Select(pc => new AdminCourseAssignmentRowViewModel
                {
                    ProfessorCourseId = pc.ProfessorCourseId,
                    CourseCode = pc.Course != null ? pc.Course.CourseCode : "",
                    CourseName = pc.Course != null ? pc.Course.CourseName : "",
                    ProfessorName = pc.Professor != null && pc.Professor.User != null
                        ? pc.Professor.User.UserFirstName + " " + pc.Professor.User.UserLastName
                        : "",
                    FacultyNumber = pc.Professor != null ? pc.Professor.FacultyNumber : "",
                    SectionName = pc.Section != null ? pc.Section.SectionName : ""
                })
                .ToListAsync();

            return new AdminDashboardViewModel
            {
                AdminName = string.IsNullOrWhiteSpace(adminName) ? "System Administrator" : adminName,
                AdminEmail = adminEmail,
                AdminCode = adminUserId > 0 ? $"ADM-{adminUserId:D3}" : "ADM-001",
                VerifiedProfessorsCount = verifiedProfs,
                PendingVerificationCount = pendingProfs,
                TotalStudentsCount = totalStudents,
                ActiveCoursesCount = activeCourses,
                StudentBlocksCount = blocksCount,
                AverageSystemRating = Math.Round(avgRating, 1),
                TotalSystemRatings = totalRatings,
                ActiveTab = normalizedTab,
                SearchQuery = term,
                Professors = professors,
                Students = students,
                Courses = courses,
                Sections = sections,
                CourseAssignments = assignments
            };
        }
    }
}
