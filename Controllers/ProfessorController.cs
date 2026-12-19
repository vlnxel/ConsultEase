using System.Security.Claims;
using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Appointments;
using ConsultEase.Services.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Controllers
{
    [Authorize(Roles = "Professor")]
    public class ProfessorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IProfessorAppointmentService _appointmentService;
        private readonly IProfessorScheduleService _scheduleService;
        private readonly IRescheduleService _rescheduleService;
        private readonly IUnavailabilityService _unavailabilityService;

        public ProfessorController(
            ApplicationDbContext context,
            IProfessorAppointmentService appointmentService,
            IProfessorScheduleService scheduleService,
            IRescheduleService rescheduleService,
            IUnavailabilityService unavailabilityService)
        {
            _context = context;
            _appointmentService = appointmentService;
            _scheduleService = scheduleService;
            _rescheduleService = rescheduleService;
            _unavailabilityService = unavailabilityService;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

        private string GetProfessorName() =>
            User.FindFirstValue(ClaimTypes.Name)
            ?? User.Identity?.Name
            ?? "Professor";

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int userId = GetUserId();
            string name = GetProfessorName();

            var vm = await _appointmentService.GetDashboardAsync(userId, name)
                     ?? new ProfessorDashboardViewModel { ProfessorName = name };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Appointments(AppointmentStatusType? status = null)
        {
            int userId = GetUserId();
            var appointments = await _appointmentService.GetProfessorAppointmentsAsync(userId, status);

            var professor = await _context.Professors
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            var availableSlots = new List<ProfessorSlotRowViewModel>();
            if (professor != null)
            {
                var now = DateTime.Now;
                var today = DateTime.Today;

                var unavailableDates = (await _context.ProfessorUnavailabilities
                        .AsNoTracking()
                        .Where(u => u.ProfessorId == professor.ProfessorId && u.DateUnavailable >= today)
                        .Select(u => u.DateUnavailable)
                        .ToListAsync())
                    .Select(d => d.Date)
                    .ToHashSet();

                var rawSlots = await _context.ConsultationSlots
                    .AsNoTracking()
                    .Where(s => s.ProfessorId == professor.ProfessorId
                             && !s.IsClosed
                             && s.ConsultationDate >= today)
                    .OrderBy(s => s.ConsultationDate)
                    .ThenBy(s => s.StartTime)
                    .Select(s => new
                    {
                        s.ConsultationId,
                        s.ConsultationDate,
                        s.StartTime,
                        s.EndTime,
                        s.MaxStudents,
                        s.ConsultationType,
                        s.RoomLocation,
                        s.MeetingLink,
                        s.IsClosed,
                        BookedCount = s.Appointments.Count(a => SeatRules.SeatTakingStatuses.Contains(a.AppointmentStatus))
                    })
                    .ToListAsync();

                availableSlots = rawSlots
                    .Where(s => s.ConsultationDate.Date + s.StartTime > now
                             && !unavailableDates.Contains(s.ConsultationDate.Date)
                             && s.BookedCount < s.MaxStudents)
                    .Select(s => new ProfessorSlotRowViewModel
                    {
                        ConsultationId = s.ConsultationId,
                        Date = s.ConsultationDate.Date,
                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        MaxStudents = s.MaxStudents,
                        Format = s.ConsultationType,
                        RoomLocation = s.RoomLocation,
                        MeetingLink = s.MeetingLink,
                        IsClosed = s.IsClosed,
                        BookedCount = s.BookedCount
                    })
                    .ToList();
            }

            var pendingReschedules = await _rescheduleService.GetPendingAsync(
                appointments.Select(a => a.AppointmentId),
                userId);

            var vm = new ProfessorAppointmentsViewModel
            {
                SelectedStatus = status,
                Appointments = appointments,
                AvailableSlots = availableSlots,
                PendingReschedules = pendingReschedules
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Schedule()
        {
            int userId = GetUserId();
            string name = GetProfessorName();
            var vm = await _scheduleService.GetScheduleAsync(userId, name);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSlot(CreateSlotInputModel input)
        {
            int userId = GetUserId();
            var result = await _scheduleService.CreateSlotAsync(userId, input);

            if (result.Succeeded)
                TempData["ScheduleSuccess"] = "Consultation slot created.";
            else
                TempData["ScheduleError"] = result.ErrorMessage ?? "Could not create consultation slot.";

            return RedirectToAction(nameof(Schedule));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSlot(int consultationId)
        {
            int userId = GetUserId();
            var result = await _scheduleService.DeleteSlotAsync(userId, consultationId);

            if (result.Succeeded)
                TempData["ScheduleSuccess"] = "Consultation slot deleted.";
            else
                TempData["ScheduleError"] = result.ErrorMessage ?? "Could not delete consultation slot.";

            return RedirectToAction(nameof(Schedule));
        }

        [HttpGet]
        public async Task<IActionResult> ConsultationHistory(string? status = null)
        {
            int userId = GetUserId();
            string professorName = GetProfessorName();

            var allAppointments = await _appointmentService.GetProfessorAppointmentsAsync(userId, null);

            var historyAppointments = allAppointments
                .Where(a => a.AppointmentStatus == AppointmentStatusType.Completed
                         || a.AppointmentStatus == AppointmentStatusType.Declined)
                .OrderByDescending(a => a.UpdatedAt ?? a.CreatedAt)
                .ToList();

            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<AppointmentStatusType>(status, ignoreCase: true, out var parsedStatus))
            {
                historyAppointments = historyAppointments
                    .Where(a => a.AppointmentStatus == parsedStatus)
                    .ToList();
            }

            var appointmentIds = historyAppointments.Select(a => a.AppointmentId).ToList();

            var rawHistories = await _context.AppointmentHistories
                .AsNoTracking()
                .Where(h => appointmentIds.Contains(h.AppointmentId))
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync();

            var changerIds = rawHistories.Select(h => h.ChangedById).Distinct().ToList();
            var userNames = await _context.Users
                .AsNoTracking()
                .Where(u => changerIds.Contains(u.UserId))
                .ToDictionaryAsync(
                    u => u.UserId,
                    u => $"{u.UserFirstName} {u.UserLastName}".Trim());

            var remarksByAppointment = await _context.Remarks
                .AsNoTracking()
                .Where(r => appointmentIds.Contains(r.AppointmentId))
                .OrderBy(r => r.CreatedAt)
                .GroupBy(r => r.AppointmentId)
                .ToDictionaryAsync(g => g.Key, g => g.Select(r => r.Message).ToList());

            var items = historyAppointments.Select(a =>
            {
                var studentName = a.Student?.User != null
                    ? $"{a.Student.User.UserFirstName} {a.Student.User.UserLastName}".Trim()
                    : $"Student #{a.StudentId}";

                var transitions = rawHistories
                    .Where(h => h.AppointmentId == a.AppointmentId)
                    .Select(h => new ConsultationHistoryEntryViewModel
                    {
                        OldStatus = h.OldStatus,
                        NewStatus = h.NewStatus,
                        ChangedByName = userNames.TryGetValue(h.ChangedById, out var n) && !string.IsNullOrWhiteSpace(n)
                            ? n
                            : $"User #{h.ChangedById}",
                        ChangedAt = h.ChangedAt
                    })
                    .ToList();

                return new ConsultationHistoryItemViewModel
                {
                    AppointmentId = a.AppointmentId,
                    AppointmentPurpose = a.AppointmentPurpose,
                    ConsultationDate = a.ConsultationSlot?.ConsultationDate ?? a.CreatedAt.Date,
                    StartTime = a.ConsultationSlot?.StartTime ?? TimeSpan.Zero,
                    EndTime = a.ConsultationSlot?.EndTime ?? TimeSpan.Zero,
                    FinalStatus = a.AppointmentStatus,
                    StudentName = studentName,
                    ProfessorName = professorName,
                    ProfessorRemarks = remarksByAppointment.TryGetValue(a.AppointmentId, out var r)
                        ? r
                        : new List<string>(),
                    Transitions = transitions
                };
            }).ToList();

            var vm = new ConsultationHistoryViewModel
            {
                RoleScope = "Professor",
                StatusFilter = status,
                Items = items
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int appointmentId, string? note = null, AppointmentStatusType? status = null, string? returnTo = null)
        {
            int userId = GetUserId();
            var result = await _appointmentService.ApproveAsync(appointmentId, userId, userId, note);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Consultation request approved.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Unable to approve request.";

            return RedirectAfterWorkflow(returnTo, status);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int appointmentId, string reason, AppointmentStatusType? status = null, string? returnTo = null)
        {
            int userId = GetUserId();
            var result = await _appointmentService.DeclineAsync(appointmentId, userId, userId, reason);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Consultation request declined.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Unable to decline request.";

            return RedirectAfterWorkflow(returnTo, status);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int appointmentId, AppointmentStatusType? status = null, string? returnTo = null)
        {
            int userId = GetUserId();
            var result = await _appointmentService.CompleteAsync(appointmentId, userId, userId);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Consultation marked as completed.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Unable to mark consultation as completed.";

            return RedirectAfterWorkflow(returnTo, status);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int appointmentId, int newSlotId, string reason, AppointmentStatusType? status = null)
        {
            int userId = GetUserId();
            var result = await _appointmentService.RescheduleAsync(appointmentId, userId, userId, newSlotId, reason);

            if (result.Success)
                TempData["WorkflowSuccess"] = "Consultation rescheduled.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Unable to reschedule consultation.";

            return RedirectToAction(nameof(Appointments), new { status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RespondReschedule(int appointmentId, bool accept, AppointmentStatusType? status = null)
        {
            int userId = GetUserId();
            var result = await _rescheduleService.RespondAsync(appointmentId, userId, isProfessor: true, accept);

            if (result.Success)
                TempData["WorkflowSuccess"] = accept ? "Reschedule request accepted." : "Reschedule request declined.";
            else
                TempData["WorkflowError"] = result.ErrorMessage ?? "Unable to respond to reschedule request.";

            return RedirectToAction(nameof(Appointments), new { status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnavailableToday(string? reason = null)
        {
            int userId = GetUserId();
            var (success, message) = await _unavailabilityService.MarkUnavailableTodayAsync(userId, reason);

            if (success)
                TempData["ProfessorSuccess"] = message;
            else
                TempData["ProfessorError"] = message;

            return RedirectToAction(nameof(Index));
        }

        private IActionResult RedirectAfterWorkflow(string? returnTo, AppointmentStatusType? status)
        {
            if (string.Equals(returnTo, "overview", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction(nameof(Index));

            return RedirectToAction(nameof(Appointments), new { status });
        }
    }
}
