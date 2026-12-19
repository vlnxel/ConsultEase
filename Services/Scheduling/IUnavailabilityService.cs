namespace ConsultEase.Services.Scheduling
{
    public interface IUnavailabilityService
    {
        Task<bool> IsUnavailableOnDateAsync(int professorId, DateTime date);
        Task<(bool Success, string Message)> MarkUnavailableTodayAsync(int userId, string? reason = null);
    }
}
