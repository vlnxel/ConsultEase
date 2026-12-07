using System.ComponentModel.DataAnnotations;
using ConsultEase.Models.Enums;
using Microsoft.AspNetCore.Http;

namespace ConsultEase.Models.ViewModels
{
    public class AppointmentRequestViewModel
    {
        [Required]
        public int ConsultationId { get; set; }

        // Read-only slot & professor summary shown on the request form
        public int ProfessorId { get; set; }
        public string ProfessorName { get; set; } = string.Empty;
        public string FacultyNumber { get; set; } = string.Empty;
        public DateTime ConsultationDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public ConsultationFormat ConsultationType { get; set; }
        public string? MeetingLink { get; set; }
        public string? RoomLocation { get; set; }
        public int RemainingSlots { get; set; }
        public int MaxStudents { get; set; }

        // Student inputs
        [Required(ErrorMessage = "Please enter the purpose of your consultation.")]
        [StringLength(1000, ErrorMessage = "Purpose cannot exceed 1000 characters.")]
        [Display(Name = "Consultation Purpose")]
        public string AppointmentPurpose { get; set; } = string.Empty;

        [Display(Name = "Supporting Attachment (Optional)")]
        public IFormFile? AttachmentFile { get; set; }
    }
}