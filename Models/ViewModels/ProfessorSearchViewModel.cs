using ConsultEase.Models.Courses;

namespace ConsultEase.Models.ViewModels
{
    public class ProfessorSearchViewModel
    {
        public string? SearchQuery { get; set; }
        public int? SelectedCourseId { get; set; }

        // false = "My Block's Profs" (default), true = "All Professors"
        public bool ShowAllProfessors { get; set; }
        public string? StudentSectionName { get; set; }

        public List<CourseOptionItem> CourseOptions { get; set; } = new();
        public List<ProfessorDirectoryItem> Professors { get; set; } = new();
    }

    public class CourseOptionItem
    {
        public int CourseId { get; set; }
        public string DisplayText { get; set; } = string.Empty;
    }

    public class ProfessorDirectoryItem
    {
        public int ProfessorId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string FacultyNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Courses { get; set; } = new();
    }
}