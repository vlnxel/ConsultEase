using System.ComponentModel.DataAnnotations;

namespace ConsultEase.Models.Accounts
{
    // Lists the kinds of accounts in the system.
    public class Role
    {
        [Key]  
        public int RoleId { get; set; }

        [Required]  
        public string RoleType { get; set; } = "";   // Admin, Professor, Student
    }
}