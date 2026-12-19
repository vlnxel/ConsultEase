using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    public class ConsultationHistoryViewModel
    {
        public string RoleScope { get; set; } = string.Empty;
        public string? StatusFilter { get; set; }
        public List<ConsultationHistoryItemViewModel> Items { get; set; } = new();
    }

    public class ConsultationHistoryItemViewModel
    {
        public int AppointmentId { get; set; }
        public string AppointmentPurpose { get; set; } = string.Empty;
        public DateTime ConsultationDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public AppointmentStatusType FinalStatus { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string ProfessorName { get; set; } = string.Empty;
        public List<string> ProfessorRemarks { get; set; } = new();
        public List<ConsultationHistoryEntryViewModel> Transitions { get; set; } = new();
    }

    public class ConsultationHistoryEntryViewModel
    {
        public AppointmentStatusType? OldStatus { get; set; }
        public AppointmentStatusType NewStatus { get; set; }
        public string ChangedByName { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
    }
}
