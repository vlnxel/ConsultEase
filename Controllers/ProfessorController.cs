using System.Security.Claims;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Appointments;
using ConsultEase.Services.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultEase.Controllers
{
    [Authorize(Roles = "Professor")]
    public class ProfessorController : Controller
    {
        private readonly IProfessorScheduleService _scheduleService;
        private readonly IProfessorAppointmentService _appointmentService;
        private readonly IAppointmentAuditService _auditService;
        private readonly IUnavailabilityService _unavailabilityService;
        private readonly IRescheduleService _rescheduleService;

        public ProfessorController(
            IProfessorScheduleService scheduleService,
            IProfessorAppointmentService appointmentService,
            IUnavailabilityService unavailabilityService,
            IAppointmentAuditService auditService,
            IRescheduleService rescheduleService)
        {
            _scheduleService = scheduleService;
            _appointmentService = appointmentService;
            _unavailabilityService = unavailabilityService;
            _auditService = auditService;
            _rescheduleService = rescheduleService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            string name = User.FindFirstValue(ClaimTypes.Name) ?? "Professor";
            var vm = await _appointmentService.GetDashboardAsync(GetUserId(), name);
            return View(vm);
        }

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
                var failedModel = await BuildScheduleModelAsync();
                failedModel.Input = input;
                ViewBag.SlotError = result.ErrorMessage;
                return View(nameof(Schedule), failedModel);
            }

            TempData["ScheduleSuccess"] = "Consultation slot posted. Students can now see it.";
            return RedirectToAction(nameof(Schedule));
        }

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

        [HttpGet]
        public async Task<IActionResult> Appointments(AppointmentStatusType? status)
        {
            var userId = GetUserId();
            var items = await _appointmentService.GetProfessorAppointmentsAsync(userId, status);
            var scheduleVm = await BuildScheduleModelAsync();

            var availableSlots = scheduleVm.UpcomingSlots
                .Where(s => !s.IsClosed && !s.IsFull && (s.Date.Date + s.StartTime > DateTime.Now))
                .OrderBy(s => s.Date)
                .ThenBy(s => s.StartTime)
                .ToList();

            var vm = new ProfessorAppointmentsViewModel
            {
                SelectedStatus = status,
                Appointments = items,
                AvailableSlots = availableSlots,
                PendingReschedules = await _rescheduleService.GetPendingAsync(items.Select(i => i.AppointmentId), userId)
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int appointmentId, string? note, AppointmentStatusType? status, string? returnTo = null)
        {
            var userId = GetUserId();
            var result = await _appointmentService.ApproveAsync(appointmentId, userId, userId, note);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Consultation request approved.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Could not approve request.";

            return RedirectAfterWorkflow(returnTo, status);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int appointmentId, string reason, AppointmentStatusType? status, string? returnTo = null)
        {
            var userId = GetUserId();
            var result = await _appointmentService.DeclineAsync(appointmentId, userId, userId, reason);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Consultation request declined.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Could not decline request.";

            return RedirectAfterWorkflow(returnTo, status);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int appointmentId, AppointmentStatusType? status)
        {
            var userId = GetUserId();
            var result = await _appointmentService.CompleteAsync(appointmentId, userId, userId);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Consultation marked as completed.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Could not mark appointment as completed.";

            return RedirectToAction(nameof(Appointments), new { status });
        }

        // Feature #9: professor asks the STUDENT to move the consultation (student must accept)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int appointmentId, int newSlotId, string reason, AppointmentStatusType? status)
        {
            var result = await _rescheduleService.RequestAsync(appointmentId, GetUserId(), true, newSlotId, reason);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Reschedule request sent. The student must accept it before the time changes.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Could not send the reschedule request.";

            return RedirectToAction(nameof(Appointments), new { status });
        }

        // Feature #9: professor accepts / declines a reschedule the STUDENT asked for
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RespondReschedule(int appointmentId, bool accept, AppointmentStatusType? status)
        {
            var result = await _rescheduleService.RespondAsync(appointmentId, GetUserId(), true, accept);

            if (result.Success)
                TempData["WorkflowSuccess"] = accept ? "Reschedule accepted. The consultation was moved." : "Reschedule declined.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Could not answer the reschedule request.";

            return RedirectToAction(nameof(Appointments), new { status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnavailableToday(string? reason = null)
        {
            int userId = GetUserId();
            if (userId <= 0)
            {
                TempData["ProfessorError"] = "Unable to identify professor account.";
                return RedirectToAction(nameof(Index));
            }

            var (success, message) = await _unavailabilityService.MarkUnavailableTodayAsync(userId, reason);

            if (success)
                TempData["ProfessorSuccess"] = message;
            else
                TempData["ProfessorError"] = message;

            return RedirectToAction(nameof(Index));
        }

        // Approve/Decline can be done from the Overview page or the Requests page; go back to where it started.
        private IActionResult RedirectAfterWorkflow(string? returnTo, AppointmentStatusType? status)
        {
            return string.Equals(returnTo, "overview", StringComparison.OrdinalIgnoreCase)
                ? RedirectToAction(nameof(Index))
                : RedirectToAction(nameof(Appointments), new { status });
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

        [HttpGet]
        public async Task<IActionResult> ConsultationHistory(string? status = null)
        {
            var vm = await _auditService.GetHistoryAsync("Professor", GetUserId(), status);
            return View(vm);
        }
    }
}
