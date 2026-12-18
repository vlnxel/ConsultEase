using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.Scheduling;
using ConsultEase.Services.Appointments;
using ConsultEase.Services.Communication;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Scheduling
{
    public class UnavailabilityService : IUnavailabilityService
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly IAppointmentAuditService _auditService;

        public UnavailabilityService(
            ApplicationDbContext context,
            INotificationService notificationService,
            IAppointmentAuditService auditService)
        {
            _context = context;
            _notificationService = notificationService;
            _auditService = auditService;
        }

        public async Task<bool> IsUnavailableOnDateAsync(int professorId, DateTime date)
        {
            var targetDate = date.Date;
            return await _context.ProfessorUnavailabilities
                .AnyAsync(u => u.ProfessorId == professorId && u.DateUnavailable.Date == targetDate);
        }

        public async Task<(bool Success, string Message)> MarkUnavailableTodayAsync(int userId, string? reason = null)
        {
            var professor = await _context.Professors
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (professor == null)
                return (false, "Professor profile not found.");

            var today = DateTime.Today;

            // 1. Record unavailability for today if not already recorded
            bool alreadyMarked = await _context.ProfessorUnavailabilities
                .AnyAsync(u => u.ProfessorId == professor.ProfessorId && u.DateUnavailable.Date == today);

            if (!alreadyMarked)
            {
                _context.ProfessorUnavailabilities.Add(new ProfessorUnavailability
                {
                    ProfessorId = professor.ProfessorId,
                    DateUnavailable = today,
                    CreatedAt = DateTime.UtcNow
                });
            }

            // 2. Close all of this professor's consultation slots scheduled for today
            var todaySlots = await _context.ConsultationSlots
                .Include(cs => cs.Appointments)
                    .ThenInclude(a => a.Student)
                        .ThenInclude(s => s!.User)
                .Where(cs => cs.ProfessorId == professor.ProfessorId && cs.ConsultationDate.Date == today)
                .ToListAsync();

            int closedSlotsCount = 0;
            var affectedAppointments = new List<Appointment>();

            foreach (var slot in todaySlots)
            {
                if (!slot.IsClosed)
                {
                    slot.IsClosed = true;
                    closedSlotsCount++;
                }

                // Collect active (Pending or Approved) appointments on today's slots
                var activeAppts = slot.Appointments
                    .Where(a => a.AppointmentStatus == AppointmentStatusType.Pending
                             || a.AppointmentStatus == AppointmentStatusType.Approved)
                    .ToList();

                affectedAppointments.AddRange(activeAppts);
            }

            await _context.SaveChangesAsync();

            // 3. Notify affected students so they know today's consultations are affected
            string profName = professor.User != null
                ? $"Prof. {professor.User.UserLastName}".Trim()
                : "Your professor";

            string noteSuffix = string.IsNullOrWhiteSpace(reason)
                ? ""
                : $" Note: {reason.Trim()}";

            int notifiedCount = 0;
            foreach (var appt in affectedAppointments)
            {
                if (appt.Student?.UserId > 0)
                {
                    await _notificationService.CreateAsync(
                        appt.Student.UserId,
                        appt.AppointmentId,
                        $"{profName} marked themselves unavailable today ({today:MMM dd, yyyy}). Your consultation \"{appt.AppointmentPurpose}\" may need rescheduling or cancellation.{noteSuffix}"
                    );
                    notifiedCount++;
                }
            }

            return (
                true,
                $"Marked unavailable for {today:MMM dd, yyyy}. Closed {closedSlotsCount} slot(s) and notified {notifiedCount} student(s)."
            );
        }
    }
}
