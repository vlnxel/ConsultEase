using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Appointments
{
    // Feature #9: either side asks to move an appointment, the other side accepts or declines.
    public interface IRescheduleService
    {
        Task<RescheduleOptionsViewModel?> GetOptionsAsync(int appointmentId, int userId, bool isProfessor);
        Task<AppointmentWorkflowResult> RequestAsync(int appointmentId, int userId, bool isProfessor, int newSlotId, string reason);
        Task<AppointmentWorkflowResult> RespondAsync(int appointmentId, int userId, bool isProfessor, bool accept);
        Task<Dictionary<int, PendingRescheduleInfo>> GetPendingAsync(IEnumerable<int> appointmentIds, int userId);
    }
}
