using System.ComponentModel.DataAnnotations;
using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    public class RemarkItemViewModel
    {
        public int RemarkId { get; set; }
        public int AuthorId { get; set; }
        public string AuthorName { get; set; } = "";
        public string AuthorRole { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public bool IsCurrentUser { get; set; }
    }

    public class RemarkThreadViewModel
    {
        public int AppointmentId { get; set; }
        public string AppointmentPurpose { get; set; } = "";
        public AppointmentStatusType AppointmentStatus { get; set; }
        public string StudentName { get; set; } = "";
        public string ProfessorName { get; set; } = "";
        public List<RemarkItemViewModel> Remarks { get; set; } = new();

        [Required(ErrorMessage = "Please enter a message before posting.")]
        [StringLength(1000, ErrorMessage = "Message cannot exceed 1,000 characters.")]
        public string NewMessage { get; set; } = "";
    }
}
