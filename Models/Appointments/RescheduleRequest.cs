using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;     
using ConsultEase.Models.Scheduling;   
using ConsultEase.Models.Enums;        

namespace ConsultEase.Models.Appointments
{
    // When student or professor asks to move an appointment to a different slot.
    public class RescheduleRequest
    {
        [Key]
        public int RequestId { get; set; }

        // The appointment that should be moved
        [ForeignKey("Appointment")]
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        // Who asked (student or professor, both are Users)
        [ForeignKey("RequestedBy")]
        public int RequestedById { get; set; }
        public User? RequestedBy { get; set; }

        // The new slot they want to move to
        [ForeignKey("NewSlot")]
        public int NewSlotId { get; set; }
        public ConsultationSlot? NewSlot { get; set; }

        [Required]
        public string Reason { get; set; } = "";
        public RescheduleStatusType Status { get; set; } = RescheduleStatusType.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
