using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    public class PendingRescheduleInfo
    {
        public int RequestId { get; set; }
        public int AppointmentId { get; set; }
        public bool RequestedByMe { get; set; }
        public string RequestedByName { get; set; } = string.Empty;
        public DateTime NewDate { get; set; }
        public TimeSpan NewStart { get; set; }
        public TimeSpan NewEnd { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class RescheduleSlotOption
    {
        public int ConsultationId { get; set; }
        public DateTime Date { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public ConsultationFormat Format { get; set; }
        public string? RoomLocation { get; set; }
        public int Remaining { get; set; }
    }

    public class RescheduleOptionsViewModel
    {
        public int AppointmentId { get; set; }
        public string ProfessorName { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public DateTime CurrentDate { get; set; }
        public TimeSpan CurrentStart { get; set; }
        public TimeSpan CurrentEnd { get; set; }
        public List<RescheduleSlotOption> Slots { get; set; } = new();
    }
}
