using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Student
{
    public interface IStudentConsultationService
    {
        Task<ProfessorSearchViewModel> SearchProfessorsAsync(string? searchQuery, int? courseId);
        Task<SlotSelectionViewModel?> GetSlotSelectionAsync(int professorId, DateTime? selectedDate);
        Task<AppointmentRequestViewModel?> GetAppointmentRequestAsync(int consultationId);
        Task<(bool Success, string? ErrorMessage, int? AppointmentId)> CreateAppointmentAsync(
            AppointmentRequestViewModel model,
            int? studentIdClaim,
            int? userIdClaim,
            string webRootPath);
        Task<MyAppointmentsViewModel> GetStudentAppointmentsAsync(
            int? studentIdClaim,
            int? userIdClaim,
            string? statusFilter);
    }
}