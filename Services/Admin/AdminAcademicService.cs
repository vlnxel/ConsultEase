using ConsultEase.Data;
using ConsultEase.Models.Accounts;
using ConsultEase.Models.Courses;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Auth;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Admin
{
    public class AdminAcademicService : IAdminAcademicService
    {
        private readonly ApplicationDbContext _context;

        public AdminAcademicService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AuthOperationResult> CreateCourseAsync(CreateCourseInputModel input)
        {
            string code = (input.CourseCode ?? string.Empty).Trim().ToUpperInvariant();
            string name = (input.CourseName ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            {
                return AuthOperationResult.Failure("Course code and course title are required.");
            }

            bool exists = await _context.Courses.AnyAsync(c => c.CourseCode.ToUpper() == code);
            if (exists)
            {
                return AuthOperationResult.Failure($"Course {code} already exists.");
            }

            _context.Courses.Add(new Course
            {
                CourseCode = code,
                CourseName = name,
                CourseIsActive = true
            });

            await _context.SaveChangesAsync();
            return AuthOperationResult.Success(new User());
        }

        public async Task<AuthOperationResult> ToggleCourseActiveAsync(int courseId)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.CourseId == courseId);
            if (course is null)
            {
                return AuthOperationResult.Failure("Course not found.");
            }

            course.CourseIsActive = !course.CourseIsActive;
            await _context.SaveChangesAsync();

            return AuthOperationResult.Success(new User());
        }

        public async Task<AuthOperationResult> CreateSectionAsync(CreateSectionInputModel input)
        {
            string sectionName = (input.SectionName ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(sectionName))
            {
                return AuthOperationResult.Failure("Student block/section name is required.");
            }

            bool exists = await _context.StudentSections
                .AnyAsync(s => s.SectionName.ToUpper() == sectionName);
            if (exists)
            {
                return AuthOperationResult.Failure($"Student block {sectionName} already exists.");
            }

            _context.StudentSections.Add(new StudentSection { SectionName = sectionName });
            await _context.SaveChangesAsync();

            return AuthOperationResult.Success(new User());
        }

        public async Task<AuthOperationResult> AssignProfessorCourseAsync(AssignProfessorCourseInputModel input)
        {
            if (input.CourseId <= 0 || input.ProfessorId <= 0 || input.SectionId <= 0)
            {
                return AuthOperationResult.Failure("Please select a course, professor, and student block.");
            }

            bool duplicate = await _context.ProfessorCourses.AnyAsync(pc =>
                pc.CourseId == input.CourseId &&
                pc.ProfessorId == input.ProfessorId &&
                pc.SectionId == input.SectionId);

            if (duplicate)
            {
                return AuthOperationResult.Failure("That professor is already assigned to this course and block.");
            }

            _context.ProfessorCourses.Add(new ProfessorCourse
            {
                CourseId = input.CourseId,
                ProfessorId = input.ProfessorId,
                SectionId = input.SectionId
            });

            await _context.SaveChangesAsync();
            return AuthOperationResult.Success(new User());
        }

        public async Task<AuthOperationResult> RemoveAssignmentAsync(int professorCourseId)
        {
            var assignment = await _context.ProfessorCourses
                .FirstOrDefaultAsync(pc => pc.ProfessorCourseId == professorCourseId);

            if (assignment is null)
            {
                return AuthOperationResult.Failure("Assignment not found.");
            }

            _context.ProfessorCourses.Remove(assignment);
            await _context.SaveChangesAsync();

            return AuthOperationResult.Success(new User());
        }
    }
}
