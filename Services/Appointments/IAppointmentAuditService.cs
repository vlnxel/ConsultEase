using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Appointments
{
    public interface IAppointmentAuditService
    {
        void RecordStatusChange(
            int appointmentId,
            int changedByUserId,
            AppointmentStatusType? oldStatus,
            AppointmentStatusType newStatus);

        Task<List<AppointmentHistory>> GetHistoryForAppointmentAsync(int appointmentId);

        Task<ConsultationHistoryViewModel> GetHistoryAsync(
            string roleScope,
            int? userId,
            string? statusFilter = null);
    }
}
