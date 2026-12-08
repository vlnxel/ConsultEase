using System.Security.Claims;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultEase.Controllers
{
    // Only logged-in professors can access this controller. Students and admins cannot.
    [Authorize(Roles = "Professor")]
    public class ProfessorController : Controller
    {
        private readonly IProfessorScheduleService _scheduleService;

        public ProfessorController(IProfessorScheduleService scheduleService)
        {
            _scheduleService = scheduleService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // PROFESSOR SCHEDULE/OFFICE HOURS PAGE SETUP
        [HttpGet]
        public async Task<IActionResult> Schedule()
        {
            return View(await BuildScheduleModelAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSlot([Bind(Prefix = "Input")] CreateSlotInputModel input)
        {
            if (!ModelState.IsValid)
            {
                var invalidModel = await BuildScheduleModelAsync();
                invalidModel.Input = input;
                return View(nameof(Schedule), invalidModel);
            }

            var result = await _scheduleService.CreateSlotAsync(GetUserId(), input);

            if (!result.Succeeded)
            {
                // Business rule failed (overlap, past time, unverified, etc.)
                // Show the page again with the error message and the user's input preserved.
                var failedModel = await BuildScheduleModelAsync();
                failedModel.Input = input;
                ViewBag.SlotError = result.ErrorMessage;
                return View(nameof(Schedule), failedModel);
            }

            TempData["ScheduleSuccess"] = "Consultation slot posted. Students can now see it.";
            return RedirectToAction(nameof(Schedule));
        }

        // REMOVE A SLOT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSlot(int consultationId)
        {
            var result = await _scheduleService.DeleteSlotAsync(GetUserId(), consultationId);

            if (result.Succeeded)
            {
                TempData["ScheduleSuccess"] = "Slot removed.";
            }
            else
            {
                TempData["ScheduleError"] = result.ErrorMessage ?? "The slot could not be removed.";
            }

            return RedirectToAction(nameof(Schedule));
        }

        private int GetUserId()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId);
            return userId;
        }

        private Task<ProfessorScheduleViewModel> BuildScheduleModelAsync()
        {
            string name = User.FindFirstValue(ClaimTypes.Name) ?? "Professor";
            return _scheduleService.GetScheduleAsync(GetUserId(), name);
        }
    }
}
