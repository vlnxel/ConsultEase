using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Communication
{
    public interface ISystemRatingService
    {
        Task<(bool Success, string? ErrorMessage)> SubmitRatingAsync(
            int studentUserId,
            int appointmentId,
            int score,
            string? feedback);

        Task<HashSet<int>> GetRatedAppointmentIdsAsync(int studentUserId);

        Task<AdminSystemRatingsViewModel> GetAdminRatingsAsync();
    }
}
