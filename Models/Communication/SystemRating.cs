using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;       
using ConsultEase.Models.Appointments;   

namespace ConsultEase.Models.Communication
{
    // It rates the APP/SYSTEM, not the professor. Only admins see it.
    public class SystemRating
    {
        [Key]
        public int RatingId { get; set; }

        [ForeignKey("Appointment")]
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        [ForeignKey("Student")]
        public int StudentId { get; set; }
        public Student? Student { get; set; }

        [Range(1, 5)]   // Only allows 1 to 5 stars.
        public int RatingScore { get; set; }
        public string? Feedback { get; set; }   // Optional comment about bugs/suggestions
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
