using System.ComponentModel.DataAnnotations;

namespace ConsultEase.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public string AdminName { get; set; } = "System Administrator";
        public string AdminEmail { get; set; } = "";
        public string AdminCode { get; set; } = "ADM-001";

        // KPI Metrics
        public int VerifiedProfessorsCount { get; set; }
        public int PendingVerificationCount { get; set; }
        public int TotalStudentsCount { get; set; }
        public int ActiveCoursesCount { get; set; }
        public int StudentBlocksCount { get; set; }
        public double AverageSystemRating { get; set; }
        public int TotalSystemRatings { get; set; }

        // Active Tab ("faculty" or "courses")
        public string ActiveTab { get; set; } = "faculty";
        public string SearchQuery { get; set; } = "";

        // Tables & Lookups
        public List<AdminProfessorRowViewModel> Professors { get; set; } = new();
        public List<AdminStudentRowViewModel> Students { get; set; } = new();
        public List<AdminCourseRowViewModel> Courses { get; set; } = new();
        public List<AdminSectionItemViewModel> Sections { get; set; } = new();
        public List<AdminCourseAssignmentRowViewModel> CourseAssignments { get; set; } = new();
    }

    public class AdminProfessorRowViewModel
    {
        public int ProfessorId { get; set; }
        public int UserId { get; set; }
        public string FacultyNumber { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public bool IsVerified { get; set; }
        public bool IsActive { get; set; }

        public string StatusLabel =>
            !IsActive ? "Deactivated" :
            !IsVerified ? "Pending Verification" :
            "Verified";
    }


    public class AdminStudentRowViewModel
    {
        public int StudentId { get; set; }
        public string StudentNumber { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string SectionName { get; set; } = "";
        public bool IsVerified { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        public string StatusLabel =>
            !IsActive ? "Deactivated" :
            !IsVerified ? "Unverified" :
            "Active";
    }

    public class AdminCourseRowViewModel
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = "";
        public string CourseName { get; set; } = "";
        public bool IsActive { get; set; }
        public int AssignedBlocksCount { get; set; }
    }

    public class AdminSectionItemViewModel
    {
        public int SectionId { get; set; }
        public string SectionName { get; set; } = "";
    }

    public class AdminCourseAssignmentRowViewModel
    {
        public int ProfessorCourseId { get; set; }
        public string CourseCode { get; set; } = "";
        public string CourseName { get; set; } = "";
        public string ProfessorName { get; set; } = "";
        public string FacultyNumber { get; set; } = "";
        public string SectionName { get; set; } = "";
    }

    public class ProvisionProfessorInputModel
    {
        [Required]
        public string FacultyNumber { get; set; } = "";

        [Required]
        public string FirstName { get; set; } = "";

        public string? MiddleName { get; set; }

        [Required]
        public string LastName { get; set; } = "";

        [Required, EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        public string TemporaryPassword { get; set; } = "";

        public List<int> CourseIds { get; set; } = new();
        public List<int> SectionIds { get; set; } = new();
    }

    public class EditProfessorInputModel
    {
        public int ProfessorId { get; set; }

        [Required]
        public string FacultyNumber { get; set; } = "";

        [Required]
        public string FirstName { get; set; } = "";

        public string? MiddleName { get; set; }

        [Required]
        public string LastName { get; set; } = "";

        [Required, EmailAddress]
        public string Email { get; set; } = "";
    }

    public class ResetProfessorPasswordInputModel
    {
        public int ProfessorId { get; set; }

        [Required]
        public string NewTemporaryPassword { get; set; } = "";
    }

    public class CreateCourseInputModel
    {
        [Required]
        public string CourseCode { get; set; } = "";

        [Required]
        public string CourseName { get; set; } = "";
    }

    public class EditCourseInputModel
    {
        public int CourseId { get; set; }

        [Required]
        public string CourseCode { get; set; } = "";

        [Required]
        public string CourseName { get; set; } = "";
    }

    public class CreateSectionInputModel
    {
        [Required]
        public string SectionName { get; set; } = "";
    }

    public class AssignProfessorCourseInputModel
    {
        public int CourseId { get; set; }
        public int ProfessorId { get; set; }
        public int SectionId { get; set; }
    }
}
