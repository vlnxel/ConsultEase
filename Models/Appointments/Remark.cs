using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ConsultEase.Models.Accounts;   

namespace ConsultEase.Models.Appointments
{
    // One note in the conversation on an appointment ticket
    // (e.g. Prof: "Please bring your printed lab quiz #2").
    public class Remark
    {
        [Key]
        public int RemarkId { get; set; }

        [ForeignKey("Appointment")]
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        // Who wrote the note (student or professor)
        [ForeignKey("Author")]
        public int AuthorId { get; set; }
        public User? Author { get; set; }

        [Required]
        public string Message { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
