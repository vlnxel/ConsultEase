using System.ComponentModel.DataAnnotations;

namespace ConsultEase.Models.Courses
{
    // Subjects offered by the department. Managed by the admin.
    public class Course
    {
        [Key]
        public int CourseId { get; set; }

        [Required]
        public string CourseCode { get; set; } = "";     

        [Required]
        public string CourseName { get; set; } = "";

        public bool CourseIsActive { get; set; } = true; // false = hidden from the system
    }
}