using System.Security.Claims;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Appointments;
using ConsultEase.Services.Communication;
using ConsultEase.Services.Student;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultEase.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly IStudentConsultationService _consultationService;
        private readonly IAppointmentAuditService _auditService;
        private readonly ISystemRatingService _ratingService;
        private readonly IRescheduleService _rescheduleService;
        private readonly IWebHostEnvironment _environment;

        public StudentController(
            IStudentConsultationService consultationService,
            IWebHostEnvironment environment,
            IAppointmentAuditService auditService,
            ISystemRatingService ratingService,
            IRescheduleService rescheduleService)
        {
            _consultationService = consultationService;
            _environment = environment;
            _auditService = auditService;
            _ratingService = ratingService;
            _rescheduleService = rescheduleService;
        }

        // Feature #2: Search & filter verified professors
        [HttpGet]
        // scope = "all" shows every professor; anything else = "My Block's Profs" (default)
        public async Task<IActionResult> Index(string? search, int? courseId, string? scope)
        {
            bool showAll = string.Equals(scope, "all", StringComparison.OrdinalIgnoreCase);
            var viewModel = await _consultationService.SearchProfessorsAsync(search, courseId, showAll, GetUserId());
            return View(viewModel);
        }

        // Student landing page: counts + all active (pending / approved) requests
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            string name = User.FindFirstValue(ClaimTypes.Name) ?? "Student";
            var viewModel = await _consultationService.GetDashboardAsync(GetUserId(), name);
            return View(viewModel);
        }

        // Student cancels their own Pending request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int appointmentId, string? returnTo)
        {
            var result = await _consultationService.CancelAppointmentAsync(appointmentId, GetUserId());

            if (result.Success)
            {
                TempData["SuccessMessage"] = "Your request was cancelled.";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "The request could not be cancelled.";
            }

            return string.Equals(returnTo, "dashboard", StringComparison.OrdinalIgnoreCase)
                ? RedirectToAction(nameof(Dashboard))
                : RedirectToAction(nameof(MyAppointments));
        }

        // Feature #4: Date & time slot selection for a chosen professor
        [HttpGet]
        public async Task<IActionResult> SelectSlot(int professorId, DateTime? date)
        {
            var viewModel = await _consultationService.GetSlotSelectionAsync(professorId, date, GetUserId());
            if (viewModel == null)
            {
                return NotFound();
            }

            return View(viewModel);
        }

        // Feature #5: Appointment request form (GET)
        [HttpGet]
        public async Task<IActionResult> BookAppointment(int consultationId)
        {
            var viewModel = await _consultationService.GetAppointmentRequestAsync(consultationId);
            if (viewModel == null)
            {
                return NotFound();
            }

            return View(viewModel);
        }

        // Feature #5: Submit appointment request (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookAppointment(AppointmentRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var refreshed = await _consultationService.GetAppointmentRequestAsync(model.ConsultationId);
                if (refreshed != null)
                {
                    refreshed.AppointmentPurpose = model.AppointmentPurpose;
                    refreshed.AttachmentFile = model.AttachmentFile;
                    return View(refreshed);
                }

                return View(model);
            }

            int? studentIdClaim = int.TryParse(User.FindFirstValue("StudentId"), out var sId) ? sId : null;
            string? rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
            int? userIdClaim = int.TryParse(rawUserId, out var uId) ? uId : null;

            var result = await _consultationService.CreateAppointmentAsync(
                model,
                studentIdClaim,
                userIdClaim,
                _environment.ContentRootPath);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not submit appointment request.");
                var refreshed = await _consultationService.GetAppointmentRequestAsync(model.ConsultationId);
                if (refreshed != null)
                {
                    refreshed.AppointmentPurpose = model.AppointmentPurpose;
                    refreshed.AttachmentFile = model.AttachmentFile;
                    return View(refreshed);
                }

                return View(model);
            }

            TempData["SuccessMessage"] = "Your consultation appointment request has been submitted and is pending professor review.";
            return RedirectToAction(nameof(MyAppointments));
        }

        // Feature #9: Student's consultation appointments & remarks
        [HttpGet]
        public async Task<IActionResult> MyAppointments(string? status)
        {
            int? studentIdClaim = int.TryParse(User.FindFirstValue("StudentId"), out var sId) ? sId : null;
            string? rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
            int? userIdClaim = int.TryParse(rawUserId, out var uId) ? uId : null;

            var viewModel = await _consultationService.GetStudentAppointmentsAsync(
                studentIdClaim,
                userIdClaim,
                status);

            ViewBag.RatedAppointmentIds = userIdClaim.HasValue
                ? await _ratingService.GetRatedAppointmentIdsAsync(userIdClaim.Value)
                : new HashSet<int>();

            ViewBag.PendingReschedules = userIdClaim.HasValue
                ? await _rescheduleService.GetPendingAsync(viewModel.Appointments.Select(a => a.AppointmentId), userIdClaim.Value)
                : new Dictionary<int, PendingRescheduleInfo>();

            return View(viewModel);
        }

        // Feature #9: page where the student picks a new time for an active appointment
        [HttpGet]
        public async Task<IActionResult> Reschedule(int appointmentId)
        {
            var userId = GetUserId();
            if (!userId.HasValue) return RedirectToAction(nameof(MyAppointments));

            var vm = await _rescheduleService.GetOptionsAsync(appointmentId, userId.Value, false);
            if (vm == null) return NotFound();
            return View(vm);
        }

        // Feature #9: student sends the reschedule request (professor must accept)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestReschedule(int appointmentId, int newSlotId, string reason)
        {
            var userId = GetUserId();
            if (!userId.HasValue) return RedirectToAction(nameof(MyAppointments));

            var result = await _rescheduleService.RequestAsync(appointmentId, userId.Value, false, newSlotId, reason);
            if (result.Success)
            {
                TempData["SuccessMessage"] = "Reschedule request sent. Your professor must accept it before the time changes.";
                return RedirectToAction(nameof(MyAppointments));
            }

            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not send the reschedule request.";
            return RedirectToAction(nameof(Reschedule), new { appointmentId });
        }

        // Feature #9: student accepts / declines a reschedule the PROFESSOR asked for
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RespondReschedule(int appointmentId, bool accept)
        {
            var userId = GetUserId();
            if (!userId.HasValue) return RedirectToAction(nameof(MyAppointments));

            var result = await _rescheduleService.RespondAsync(appointmentId, userId.Value, false, accept);
            if (result.Success)
                TempData["SuccessMessage"] = accept ? "Reschedule accepted. Your appointment was moved." : "Reschedule declined. Your appointment stays as it was.";
            else
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not answer the reschedule request.";

            return RedirectToAction(nameof(MyAppointments));
        }

        // Feature #13: Submit System Smoothness Rating (completed appointments only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RateSystem(int appointmentId, int ratingScore, string? feedback)
        {
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Unable to identify your account. Please sign in again.";
                return RedirectToAction(nameof(MyAppointments));
            }

            var result = await _ratingService.SubmitRatingAsync(userId.Value, appointmentId, ratingScore, feedback);
            if (result.Success)
            {
                TempData["SuccessMessage"] = "Thank you for rating the system!";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not submit your rating.";
            }

            return RedirectToAction(nameof(MyAppointments));
        }

        // Reads the logged-in user's ID from the login cookie
        private int? GetUserId()
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        }

        [HttpGet]
        public async Task<IActionResult> ConsultationHistory(string? status = null)
        {
            var vm = await _auditService.GetHistoryAsync("Student", GetUserId(), status);
            return View(vm);
        }
    }
}
