using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;       
using ConsultEase.Models.Appointments;   

namespace ConsultEase.Models.Communication
{
    public class Notification
    {
        [Key]
        public int NotificationId { get; set; }

        // The person who receives the alert/notification
        [ForeignKey("User")]
        public int UserId { get; set; }
        public User? User { get; set; }

        // The appointment the alert is about
        [ForeignKey("Appointment")]
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        [Required]
        public string Message { get; set; } = "";   // e.g. "Your request was approved"
        public bool IsRead { get; set; }            
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
