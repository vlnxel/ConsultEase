using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Appointments
{
    public interface IProfessorAppointmentService
    {
        Task<ProfessorDashboardViewModel> GetDashboardAsync(int professorUserId, string professorName);
        Task<List<Appointment>> GetProfessorAppointmentsAsync(int professorUserId, AppointmentStatusType? statusFilter = null);
        Task<AppointmentWorkflowResult> ApproveAsync(int appointmentId, int professorUserId, int authorUserId, string? note = null);
        Task<AppointmentWorkflowResult> DeclineAsync(int appointmentId, int professorUserId, int authorUserId, string reason);
        Task<AppointmentWorkflowResult> CompleteAsync(int appointmentId, int professorUserId, int authorUserId);
    }
}