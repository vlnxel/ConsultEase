using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    public class MyAppointmentsViewModel
    {
        public string? StatusFilter { get; set; }
        public List<StudentAppointmentItemViewModel> Appointments { get; set; } = new();
    }

    public class StudentAppointmentItemViewModel
    {
        public int AppointmentId { get; set; }
        public string ProfessorName { get; set; } = string.Empty;
        public string FacultyNumber { get; set; } = string.Empty;
        public DateTime ConsultationDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public ConsultationFormat ConsultationType { get; set; }
        public string? RoomLocation { get; set; }
        public string? MeetingLink { get; set; }
        public string AppointmentPurpose { get; set; } = string.Empty;
        public string? AttachmentPath { get; set; }
        public AppointmentStatusType AppointmentStatus { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<AppointmentRemarkItemViewModel> Remarks { get; set; } = new();
    }

    public class AppointmentRemarkItemViewModel
    {
        public int RemarkId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}