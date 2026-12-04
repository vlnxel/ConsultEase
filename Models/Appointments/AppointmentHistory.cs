using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;  
using ConsultEase.Models.Enums;      

namespace ConsultEase.Models.Appointments
{
    public class AppointmentHistory
    {
        [Key]
        public int HistoryId { get; set; }

        [ForeignKey("Appointment")]
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        // Who made the change
        [ForeignKey("ChangedBy")]
        public int ChangedById { get; set; }
        public User? ChangedBy { get; set; }

        public AppointmentStatusType? OldStatus { get; set; }  // Empty when the appointment is first created
        public AppointmentStatusType NewStatus { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    }
}
