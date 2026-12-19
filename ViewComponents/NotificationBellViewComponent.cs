using System.Security.Claims;
using ConsultEase.Services.Communication;
using Microsoft.AspNetCore.Mvc;

namespace ConsultEase.ViewComponents
{
    public class NotificationBellViewComponent : ViewComponent
    {
        private readonly INotificationService _notificationService;

        public NotificationBellViewComponent(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var claimsPrincipal = User as ClaimsPrincipal;
            string? rawUserId = claimsPrincipal?.FindFirstValue(ClaimTypes.NameIdentifier)
                                ?? claimsPrincipal?.FindFirstValue("UserId");

            int unreadCount = 0;
            if (int.TryParse(rawUserId, out int userId))
            {
                unreadCount = await _notificationService.GetUnreadCountAsync(userId);
            }

            return View(unreadCount);
        }
    }
}
