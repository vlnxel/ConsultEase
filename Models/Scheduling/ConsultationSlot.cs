using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;       
using ConsultEase.Models.Appointments;   
using ConsultEase.Models.Enums;          

namespace ConsultEase.Models.Scheduling
{
    // An open time window posted by a professor. Students book appointments into it.
    public class ConsultationSlot
    {
        [Key]
        public int ConsultationId { get; set; }

        [ForeignKey("Professor")]
        public int ProfessorId { get; set; }
        public Professor? Professor { get; set; }

        public DateTime ConsultationDate { get; set; }   
        public TimeSpan StartTime { get; set; }          
        public TimeSpan EndTime { get; set; }            
        public int MaxStudents { get; set; }             

        public ConsultationFormat ConsultationType { get; set; }  // F2F or Online
        public string? MeetingLink { get; set; }         // Only filled if Online
        public string? RoomLocation { get; set; }        // Only filled if F2F

        public bool IsClosed { get; set; }               // true when professor presses "Unavailable Today"

        // All appointments booked into this slot (counting them tells you if it is full)
        public List<Appointment> Appointments { get; set; } = new();
    }
}
