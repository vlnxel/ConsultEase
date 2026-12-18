using ConsultEase.Models.Appointments;

namespace ConsultEase.Models.ViewModels
{
    // Everything the professor Overview (dashboard) page needs in one object.
    public class ProfessorDashboardViewModel
    {
        public string ProfessorName { get; set; } = "";
        public bool IsVerified { get; set; }

        // Pending requests waiting for the professor's decision (newest first)
        public List<Appointment> PendingRequests { get; set; } = new();

        // Approved consultations happening today (earliest first)
        public List<Appointment> TodayAppointments { get; set; } = new();

        // Reschedule requests from students that are waiting for this professor's answer
        public int RescheduleWaitingCount { get; set; }

        public int PendingCount => PendingRequests.Count;
        public int TodayCount => TodayAppointments.Count;
    }
}
