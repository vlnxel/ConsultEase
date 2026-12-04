using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConsultEase.Models.Accounts
{
    public class Professor
    {
        [Key]
        public int ProfessorId { get; set; }

        [ForeignKey("User")]
        public int UserId { get; set; }
        public User? User { get; set; }

        // Admin must set this to true before the professor can post slots
        public bool IsVerified { get; set; } = false;   

        [Required]
        public string FacultyNumber { get; set;} = "";

    }
}