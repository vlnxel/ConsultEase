using System.Security.Claims;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Appointments;
using ConsultEase.Services.Communication;
using ConsultEase.Services.Admin;
using ConsultEase.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultEase.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminDashboardService _dashboardService;
        private readonly IAdminFacultyService _facultyService;
        private readonly IAdminAcademicService _academicService;
        private readonly IAppointmentAuditService _auditService;
        private readonly ISystemRatingService _ratingService;

        public AdminController(
            IAdminDashboardService dashboardService,
            IAdminFacultyService facultyService,
            IAdminAcademicService academicService,
            IAppointmentAuditService auditService,
            ISystemRatingService ratingService)
        {
            _dashboardService = dashboardService;
            _facultyService = facultyService;
            _academicService = academicService;
            _auditService = auditService;
            _ratingService = ratingService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string tab = "overview", string? search = null)
        {
            string adminName = User.FindFirstValue(ClaimTypes.Name) ?? "System Administrator";
            string adminEmail = User.FindFirstValue(ClaimTypes.Email) ?? "";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int adminUserId);

            var model = await _dashboardService.GetDashboardAsync(
                adminName,
                adminEmail,
                adminUserId,
                tab,
                search);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProvisionProfessor(ProvisionProfessorInputModel input)
        {
            var result = await _facultyService.ProvisionProfessorAsync(input);
            SetStatusMessage(result, $"Provisioned verified faculty account for {input.FirstName} {input.LastName}.");
            return RedirectToAction(nameof(Index), new { tab = "overview" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyProfessor(int professorId)
        {
            var result = await _facultyService.VerifyProfessorAsync(professorId);
            SetStatusMessage(result, "Professor account verified.");
            return RedirectToAction(nameof(Index), new { tab = "faculty" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeclineProfessor(int professorId)
        {
            var result = await _facultyService.DeclineProfessorAsync(professorId);
            SetStatusMessage(result, "Faculty registration declined and account deactivated.");
            return RedirectToAction(nameof(Index), new { tab = "faculty" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleProfessorActive(int professorId, bool isActive)
        {
            var result = await _facultyService.SetProfessorActiveStatusAsync(professorId, isActive);
            SetStatusMessage(result, isActive ? "Professor account reactivated." : "Professor account deactivated.");
            return RedirectToAction(nameof(Index), new { tab = "faculty" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStudentActive(int studentId, bool isActive, string? search = null)
        {
            var result = await _facultyService.SetStudentActiveStatusAsync(studentId, isActive);
            SetStatusMessage(result, isActive ? "Student account reactivated." : "Student account deactivated.");
            return RedirectToAction(nameof(Index), new { tab = "students", search });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfessor(EditProfessorInputModel input)
        {
            var result = await _facultyService.UpdateProfessorDetailsAsync(input);
            SetStatusMessage(result, $"Updated details for {input.FirstName} {input.LastName}.");
            return RedirectToAction(nameof(Index), new { tab = "faculty" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetProfessorPassword(ResetProfessorPasswordInputModel input)
        {
            var result = await _facultyService.ResetProfessorPasswordAsync(input);
            SetStatusMessage(result, "Temporary password updated.");
            return RedirectToAction(nameof(Index), new { tab = "faculty" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(CreateCourseInputModel input)
        {
            var result = await _academicService.CreateCourseAsync(input);
            SetStatusMessage(result, $"Added course {input.CourseCode.Trim().ToUpperInvariant()}.");
            return RedirectToAction(nameof(Index), new { tab = "courses" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(EditCourseInputModel input, string? returnTab = null)
        {
            var result = await _academicService.EditCourseAsync(input);
            SetStatusMessage(result, $"Updated course {input.CourseCode.Trim().ToUpperInvariant()}.");
            string targetTab = string.Equals(returnTab, "subjects", StringComparison.OrdinalIgnoreCase) ? "subjects" : "courses";
            return RedirectToAction(nameof(Index), new { tab = targetTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleCourseActive(int courseId, string? returnTab = null)
        {
            var result = await _academicService.ToggleCourseActiveAsync(courseId);
            SetStatusMessage(result, "Updated course status.");
            string targetTab = string.Equals(returnTab, "subjects", StringComparison.OrdinalIgnoreCase)
                ? "subjects"
                : "courses";
            return RedirectToAction(nameof(Index), new { tab = targetTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSection(CreateSectionInputModel input)
        {
            var result = await _academicService.CreateSectionAsync(input);
            SetStatusMessage(result, $"Added student block {input.SectionName.Trim().ToUpperInvariant()}.");
            return RedirectToAction(nameof(Index), new { tab = "courses" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignProfessorCourse(AssignProfessorCourseInputModel input)
        {
            var result = await _academicService.AssignProfessorCourseAsync(input);
            SetStatusMessage(result, "Assigned faculty load to course and student block.");
            return RedirectToAction(nameof(Index), new { tab = "courses" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAssignment(int professorCourseId)
        {
            var result = await _academicService.RemoveAssignmentAsync(professorCourseId);
            SetStatusMessage(result, "Removed course assignment.");
            return RedirectToAction(nameof(Index), new { tab = "courses" });
        }

        private void SetStatusMessage(AuthOperationResult result, string successText)
        {
            if (result.Succeeded)
            {
                TempData["AdminSuccess"] = successText;
            }
            else
            {
                TempData["AdminError"] = result.ErrorMessage ?? "Action could not be completed.";
            }
        }

        [HttpGet]
        // Feature #13: Admin view for System Smoothness Ratings & Feedback
        [HttpGet]
        public async Task<IActionResult> SystemRatings()
        {
            var viewModel = await _ratingService.GetAdminRatingsAsync();
            return View(viewModel);
        }

        public async Task<IActionResult> ConsultationHistory(string? status = null)
        {
            var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(idClaim, out int adminUserId);
            ViewBag.AdminCode = adminUserId > 0 ? $"ADM-{adminUserId:D3}" : "ADM-001";

            var vm = await _auditService.GetHistoryAsync("Admin", null, status);
            return View(vm);
        }
    }
}
