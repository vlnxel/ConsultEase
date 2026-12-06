using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Auth
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardViewModel> GetDashboardAsync(
            string adminName,
            string adminEmail,
            int adminUserId,
            string activeTab = "faculty",
            string? search = null);
    }
}
