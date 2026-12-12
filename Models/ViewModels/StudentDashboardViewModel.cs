namespace ConsultEase.Models.ViewModels
{
    // Everything the student's landing page needs
    public class StudentDashboardViewModel
    {
        public string StudentName { get; set; } = "";
        public string? SectionName { get; set; }

        // Numbers for the stat cards
        public int PendingCount { get; set; }
        public int UpcomingApprovedCount { get; set; }
        public int CompletedCount { get; set; }
        public int TotalCount { get; set; }

        // The soonest approved consultation (shown under the "Upcoming" card)
        public StudentAppointmentItemViewModel? NextAppointment { get; set; }

        // Requests still in progress: Pending, Approved (not yet finished), RescheduleRequested
        public List<StudentAppointmentItemViewModel> ActiveRequests { get; set; } = new();

        // The latest finished ones (Declined, Completed, Cancelled)
        public List<StudentAppointmentItemViewModel> RecentHistory { get; set; } = new();
    }
}
