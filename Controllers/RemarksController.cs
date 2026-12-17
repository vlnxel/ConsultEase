using System.Security.Claims;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultEase.Controllers
{
    [Authorize(Roles = "Student,Professor")]
    public class RemarksController : Controller
    {
        private readonly IRemarkService _remarkService;

        public RemarksController(IRemarkService remarkService)
        {
            _remarkService = remarkService;
        }

        private int GetCurrentUserId()
        {
            string? rawId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? User.FindFirstValue("UserId");
            return int.TryParse(rawId, out int id) ? id : 0;
        }

        [HttpGet]
        public async Task<IActionResult> Thread(int appointmentId)
        {
            int userId = GetCurrentUserId();
            bool isProfessor = User.IsInRole("Professor");

            var vm = await _remarkService.GetThreadAsync(appointmentId, userId, isProfessor);
            if (vm == null) return NotFound();

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(RemarkThreadViewModel model)
        {
            int userId = GetCurrentUserId();
            bool isProfessor = User.IsInRole("Professor");

            var (success, error) = await _remarkService.AddRemarkAsync(
                model.AppointmentId,
                userId,
                isProfessor,
                model.NewMessage
            );

            if (!success)
            {
                TempData["RemarkError"] = error ?? "Unable to post remark.";
            }
            else
            {
                TempData["RemarkSuccess"] = "Remark added.";
            }

            return RedirectToAction(nameof(Thread), new { appointmentId = model.AppointmentId });
        }
    }
}
