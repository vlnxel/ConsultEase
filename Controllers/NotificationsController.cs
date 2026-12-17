using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Communication;

namespace ConsultEase.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Challenge();

            var notifications = await _notificationService.GetForUserAsync(userId.Value, take: 50);
            var unreadCount = await _notificationService.GetUnreadCountAsync(userId.Value);

            var vm = new NotificationCenterViewModel
            {
                UnreadCount = unreadCount,
                Items = notifications.Select(n => new NotificationItemViewModel
                {
                    NotificationId = n.NotificationId,
                    AppointmentId = n.AppointmentId,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                    AppointmentPurpose = n.Appointment?.AppointmentPurpose ?? $"Appointment #{n.AppointmentId}"
                }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Challenge();

            await _notificationService.MarkAsReadAsync(id, userId.Value);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Challenge();

            await _notificationService.MarkAllAsReadAsync(userId.Value);
            return RedirectToAction(nameof(Index));
        }

        private int? GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var userId) ? userId : null;
        }
    }
}
