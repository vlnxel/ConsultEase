using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    // One open slot the user can pick as the new time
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

    // Data for the "Request Reschedule" page
    public class RescheduleOptionsViewModel
    {
        public int AppointmentId { get; set; }
        public string ProfessorName { get; set; } = "";
        public string StudentName { get; set; } = "";
        public string Purpose { get; set; } = "";
        public DateTime CurrentDate { get; set; }
        public TimeSpan CurrentStart { get; set; }
        public TimeSpan CurrentEnd { get; set; }
        public List<RescheduleSlotOption> Slots { get; set; } = new();
    }

    // An open reschedule request waiting for the other person's answer
    public class PendingRescheduleInfo
    {
        public int RequestId { get; set; }
        public int AppointmentId { get; set; }
        public bool RequestedByMe { get; set; }       // true = I asked, so I'm waiting; false = I must answer
        public string RequestedByName { get; set; } = "";
        public DateTime NewDate { get; set; }
        public TimeSpan NewStart { get; set; }
        public TimeSpan NewEnd { get; set; }
        public string Reason { get; set; } = "";
    }
}
