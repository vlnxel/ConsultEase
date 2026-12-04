using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;     
using ConsultEase.Models.Scheduling;   
using ConsultEase.Models.Enums;       

namespace ConsultEase.Models.Appointments
{
    // Student's booking for a consultation slot.
    public class Appointment
    {
        [Key]
        public int AppointmentId { get; set; }

        // Which slot the student booked
        [ForeignKey("ConsultationSlot")]
        public int ConsultationId { get; set; }
        public ConsultationSlot? ConsultationSlot { get; set; }

        // Which student booked it
        [ForeignKey("Student")]
        public int StudentId { get; set; }
        public Student? Student { get; set; }

        [Required]
        public string AppointmentPurpose { get; set; } = "";   
        public string? AttachmentPath { get; set; }            // Optional uploaded file location

        // Starts as Pending.. professor changes it to Approved / Declined / Completed
        public AppointmentStatusType AppointmentStatus { get; set; } = AppointmentStatusType.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }               

        // The notes thread on this ticket
        public List<Remark> Remarks { get; set; } = new();
    }
}
