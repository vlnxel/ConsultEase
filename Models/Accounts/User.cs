using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConsultEase.Models.Accounts
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [ForeignKey("Role")]      
        public int RoleId { get; set; }
        public Role? Role { get; set; }   

        [Required, EmailAddress]   // Must not be empty and must look like an email
        public string UserEmail { get; set; } = "";

        [Required]
        public string UserPassword { get; set; } = "";   // Save a HASHED password, never plain text

        [Required]
        public string UserFirstName { get; set; } = "";
        public string? UserMiddleName { get; set; }      // "?" = optional, can be empty
        [Required]
        public string UserLastName { get; set; } = "";
        
        public bool UserIsVerified { get; set; }         // True once approved
        public bool UserIsActive { get; set; } = true;   // False = banned/deactivated by admin
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // Auto-filled with today's date/time

    }
}