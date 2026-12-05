using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;

namespace ConsultEase.Models.Courses
{
    // Which professor teaches which course to which section.
    public class ProfessorCourse
    {
        [Key]
        public int ProfessorCourseId { get; set; }

        [ForeignKey("Course")]
        public int CourseId { get; set; }
        public Course? Course { get; set; }

        [ForeignKey("Professor")]
        public int ProfessorId { get; set; }
        public Professor? Professor { get; set; }

        [ForeignKey("Section")]
        public int SectionId { get; set; }
        public StudentSection? Section { get; set; }
    }
}