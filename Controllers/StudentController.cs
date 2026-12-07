using System.Security.Claims;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Student;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultEase.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly IStudentConsultationService _consultationService;
        private readonly IWebHostEnvironment _environment;

        public StudentController(
            IStudentConsultationService consultationService,
            IWebHostEnvironment environment)
        {
            _consultationService = consultationService;
            _environment = environment;
        }

        // Feature #2: Search & filter verified professors
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int? courseId)
        {
            var viewModel = await _consultationService.SearchProfessorsAsync(search, courseId);
            return View(viewModel);
        }

        // Feature #4: Date & time slot selection for a chosen professor
        [HttpGet]
        public async Task<IActionResult> SelectSlot(int professorId, DateTime? date)
        {
            var viewModel = await _consultationService.GetSlotSelectionAsync(professorId, date);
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
                _environment.WebRootPath);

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

            return View(viewModel);
        }
    }
}