using System.ComponentModel.DataAnnotations;

namespace ConsultEase.Models.Accounts
{
    public class StudentSection
    {
        [Key]
        public int SectionId { get; set; }

        [Required]
        public string SectionName { get; set; } = "";   
    }
}