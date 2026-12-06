using ConsultEase.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ConsultEase.Services.Admin
{
    public class SignalRAdminDashboardNotifier : IAdminDashboardNotifier
    {
        private readonly IHubContext<AdminHub> _hubContext;

        public SignalRAdminDashboardNotifier(IHubContext<AdminHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyStudentCountUpdatedAsync(int totalStudentsCount)
        {
            await _hubContext.Clients.All.SendAsync("StudentCountUpdated", totalStudentsCount);
        }
    }
}
