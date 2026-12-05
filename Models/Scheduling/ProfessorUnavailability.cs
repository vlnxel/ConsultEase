using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;   // Professor

namespace ConsultEase.Models.Scheduling
{
    // Records the days a professor marked themselves unavailable
    public class ProfessorUnavailability
    {
        [Key]
        public int UnavailabilityId { get; set; }

        [ForeignKey("Professor")]
        public int ProfessorId { get; set; }
        public Professor? Professor { get; set; }

        public DateTime DateUnavailable { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
