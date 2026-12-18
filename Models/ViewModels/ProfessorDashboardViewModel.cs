using ConsultEase.Models.Appointments;

namespace ConsultEase.Models.ViewModels
{
    public class ProfessorDashboardViewModel
    {
        public string ProfessorName { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
        public List<Appointment> PendingRequests { get; set; } = new();
        public int RescheduleWaitingCount { get; set; }
        public List<Appointment> TodayAppointments { get; set; } = new();
    }
}
