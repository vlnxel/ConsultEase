using ConsultEase.Models.Communication;

namespace ConsultEase.Services.Communication
{
    public interface INotificationService
    {
        Task CreateAsync(int userId, int appointmentId, string message);
        Task<List<Notification>> GetForUserAsync(int userId, int take = 20);
        Task<int> GetUnreadCountAsync(int userId);
        Task<bool> MarkAsReadAsync(int notificationId, int userId);
        Task MarkAllAsReadAsync(int userId);
    }
}
