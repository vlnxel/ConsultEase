using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConsultEase.Models.Accounts
{
    public class Student
    {
        [Key]
        public int StudentId { get; set; }

        [ForeignKey("User")]
        public int UserId { get; set; }
        public User? User { get; set; }

        [ForeignKey("Section")]
        public int SectionId { get; set; }
        public StudentSection? Section { get; set; }

        [Required]
        public string StudentNumber { get; set; } = "";
    }
}