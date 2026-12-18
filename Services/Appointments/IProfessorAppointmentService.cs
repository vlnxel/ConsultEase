using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Appointments
{
    public interface IProfessorAppointmentService
    {
        Task<ProfessorDashboardViewModel> GetDashboardAsync(int userId, string professorName);
        Task<List<Appointment>> GetProfessorAppointmentsAsync(int professorId, AppointmentStatusType? statusFilter = null);
        Task<AppointmentWorkflowResult> ApproveAsync(int appointmentId, int professorId, int professorUserId, string? note = null);
        Task<AppointmentWorkflowResult> DeclineAsync(int appointmentId, int professorId, int professorUserId, string reason);
        Task<AppointmentWorkflowResult> CompleteAsync(int appointmentId, int professorId, int professorUserId);
        Task<AppointmentWorkflowResult> RescheduleAsync(int appointmentId, int professorUserId, int authorUserId, int newSlotId, string reason);
    }
}
