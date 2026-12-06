namespace ConsultEase.Services.Admin
{
    public interface IAdminDashboardNotifier
    {
        Task NotifyStudentCountUpdatedAsync(int totalStudentsCount);
    }
}
