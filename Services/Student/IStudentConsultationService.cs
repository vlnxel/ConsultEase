using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Student
{
    public interface IStudentConsultationService
    {
        Task<ProfessorSearchViewModel> SearchProfessorsAsync(string? searchQuery, int? courseId, bool showAllProfessors, int? userId);
        Task<SlotSelectionViewModel?> GetSlotSelectionAsync(int professorId, DateTime? selectedDate, int? userId);
        Task<AppointmentRequestViewModel?> GetAppointmentRequestAsync(int consultationId);
        Task<(bool Success, string? ErrorMessage, int? AppointmentId)> CreateAppointmentAsync(
            AppointmentRequestViewModel model,
            int? studentIdClaim,
            int? userIdClaim,
            string webRootPath);
        Task<StudentDashboardViewModel> GetDashboardAsync(int? userId, string studentName);
        Task<(bool Success, string? ErrorMessage)> CancelAppointmentAsync(int appointmentId, int? userId);
        Task<MyAppointmentsViewModel> GetStudentAppointmentsAsync(
            int? studentIdClaim,
            int? userIdClaim,
            string? statusFilter);
    }
}