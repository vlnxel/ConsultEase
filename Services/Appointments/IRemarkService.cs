using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Appointments
{
    public interface IRemarkService
    {
        Task<RemarkThreadViewModel?> GetThreadAsync(int appointmentId, int currentUserId, bool isProfessor);
        Task<(bool Success, string? Error)> AddRemarkAsync(int appointmentId, int authorUserId, bool isProfessor, string message);
    }
}
