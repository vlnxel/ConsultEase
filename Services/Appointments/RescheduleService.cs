using System.Data;
using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.Scheduling;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Communication;
using ConsultEase.Services.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Appointments
{
    public class RescheduleService : IRescheduleService
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly IAppointmentAuditService _auditService;

        public RescheduleService(
            ApplicationDbContext context,
            INotificationService notificationService,
            IAppointmentAuditService auditService)
        {
            _context = context;
            _notificationService = notificationService;
            _auditService = auditService;
        }

        // ---------- helpers ----------

        private static string Time(TimeSpan t) => DateTime.Today.Add(t).ToString("h:mm tt");
        private static string FullName(Models.Accounts.User? u) =>
            u == null ? "" : $"{u.UserFirstName} {u.UserLastName}".Trim();

        // Loads the appointment ONLY if this user is its student or its professor.
        private async Task<Appointment?> LoadForPartyAsync(int appointmentId, int userId, bool isProfessor)
        {
            var appt = await _context.Appointments
                .Include(a => a.ConsultationSlot).ThenInclude(s => s!.Professor).ThenInclude(p => p!.User)
                .Include(a => a.Student).ThenInclude(s => s!.User)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appt == null) return null;

            bool owns = isProfessor
                ? appt.ConsultationSlot?.Professor?.UserId == userId
                : appt.Student?.UserId == userId;

            return owns ? appt : null;
        }

        // A slot is usable as a NEW time only if it is the same professor's, open, in the future,
        // not on an unavailable day, and not full (the appointment being moved does not count).
        private async Task<string?> ValidateNewSlotAsync(ConsultationSlot? slot, Appointment appt)
        {
            if (slot == null || slot.ProfessorId != appt.ConsultationSlot!.ProfessorId)
                return "The selected consultation slot was not found.";
            if (slot.ConsultationId == appt.ConsultationId)
                return "Please select a different consultation slot.";
            if (slot.IsClosed)
                return "The selected consultation slot is closed.";
            if (slot.ConsultationDate.Date + slot.StartTime <= DateTime.Now)
                return "The new consultation slot must be in the future.";

            bool unavailable = await _context.ProfessorUnavailabilities
                .AnyAsync(u => u.ProfessorId == slot.ProfessorId && u.DateUnavailable.Date == slot.ConsultationDate.Date);
            if (unavailable)
                return "The professor is marked unavailable on that date.";

            int taken = await _context.Appointments.CountAsync(a =>
                a.ConsultationId == slot.ConsultationId &&
                a.AppointmentId != appt.AppointmentId &&
                SeatRules.SeatTakingStatuses.Contains(a.AppointmentStatus));
            if (taken >= slot.MaxStudents)
                return "The selected consultation slot is already full.";

            // Student must not already hold a seat in the target slot
            bool studentAlreadyThere = await _context.Appointments.AnyAsync(a =>
                a.ConsultationId == slot.ConsultationId &&
                a.StudentId == appt.StudentId &&
                a.AppointmentId != appt.AppointmentId &&
                SeatRules.SeatTakingStatuses.Contains(a.AppointmentStatus));
            if (studentAlreadyThere)
                return "The student already has an active request in that slot.";

            return null;
        }

        // ---------- the page that lists possible new times ----------

        public async Task<RescheduleOptionsViewModel?> GetOptionsAsync(int appointmentId, int userId, bool isProfessor)
        {
            var appt = await LoadForPartyAsync(appointmentId, userId, isProfessor);
            if (appt?.ConsultationSlot == null) return null;

            var slot = appt.ConsultationSlot;
            var now = DateTime.Now;

            var unavailableDates = (await _context.ProfessorUnavailabilities
                    .Where(u => u.ProfessorId == slot.ProfessorId && u.DateUnavailable >= DateTime.Today)
                    .Select(u => u.DateUnavailable)
                    .ToListAsync())
                .Select(d => d.Date).ToHashSet();

            var raw = await _context.ConsultationSlots
                .AsNoTracking()
                .Where(s => s.ProfessorId == slot.ProfessorId
                         && !s.IsClosed
                         && s.ConsultationId != slot.ConsultationId
                         && s.ConsultationDate >= DateTime.Today)
                .OrderBy(s => s.ConsultationDate).ThenBy(s => s.StartTime)
                .Select(s => new
                {
                    s.ConsultationId, s.ConsultationDate, s.StartTime, s.EndTime,
                    s.ConsultationType, s.RoomLocation, s.MaxStudents,
                    Taken = s.Appointments.Count(a => SeatRules.SeatTakingStatuses.Contains(a.AppointmentStatus))
                })
                .ToListAsync();

            var options = raw
                .Where(s => s.ConsultationDate.Date + s.StartTime > now
                         && !unavailableDates.Contains(s.ConsultationDate.Date)
                         && s.Taken < s.MaxStudents)
                .Select(s => new RescheduleSlotOption
                {
                    ConsultationId = s.ConsultationId,
                    Date = s.ConsultationDate.Date,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    Format = s.ConsultationType,
                    RoomLocation = s.RoomLocation,
                    Remaining = s.MaxStudents - s.Taken
                }).ToList();

            return new RescheduleOptionsViewModel
            {
                AppointmentId = appt.AppointmentId,
                ProfessorName = FullName(slot.Professor?.User),
                StudentName = FullName(appt.Student?.User),
                Purpose = appt.AppointmentPurpose,
                CurrentDate = slot.ConsultationDate.Date,
                CurrentStart = slot.StartTime,
                CurrentEnd = slot.EndTime,
                Slots = options
            };
        }

        // ---------- step 1: someone asks for a new time ----------

        public async Task<AppointmentWorkflowResult> RequestAsync(
            int appointmentId, int userId, bool isProfessor, int newSlotId, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return AppointmentWorkflowResult.Fail("Please type a reason for the schedule change.");

            var appt = await LoadForPartyAsync(appointmentId, userId, isProfessor);
            if (appt?.ConsultationSlot == null)
                return AppointmentWorkflowResult.Fail("Appointment not found.");

            if (appt.AppointmentStatus == AppointmentStatusType.RescheduleRequested)
                return AppointmentWorkflowResult.Fail("This appointment already has a reschedule request waiting for an answer.");

            if (appt.AppointmentStatus != AppointmentStatusType.Pending &&
                appt.AppointmentStatus != AppointmentStatusType.Approved)
                return AppointmentWorkflowResult.Fail($"Cannot reschedule an appointment that is already {appt.AppointmentStatus}.");

            if (appt.ConsultationSlot.ConsultationDate.Date + appt.ConsultationSlot.StartTime <= DateTime.Now)
                return AppointmentWorkflowResult.Fail("This consultation has already started or passed.");

            var newSlot = await _context.ConsultationSlots.FirstOrDefaultAsync(s => s.ConsultationId == newSlotId);
            var error = await ValidateNewSlotAsync(newSlot, appt);
            if (error != null) return AppointmentWorkflowResult.Fail(error);

            var oldStatus = appt.AppointmentStatus;
            string cleanReason = reason.Trim();

            appt.AppointmentStatus = AppointmentStatusType.RescheduleRequested;
            appt.UpdatedAt = DateTime.UtcNow;

            _context.RescheduleRequests.Add(new RescheduleRequest
            {
                AppointmentId = appt.AppointmentId,
                RequestedById = userId,
                NewSlotId = newSlot!.ConsultationId,
                Reason = cleanReason,
                Status = RescheduleStatusType.Pending,
                CreatedAt = DateTime.UtcNow
            });

            appt.Remarks.Add(new Remark
            {
                AuthorId = userId,
                Message = $"[Reschedule requested] {cleanReason}",
                CreatedAt = DateTime.UtcNow
            });

            _auditService.RecordStatusChange(appt.AppointmentId, userId, oldStatus, AppointmentStatusType.RescheduleRequested);
            await _context.SaveChangesAsync();

            // Tell the OTHER person
            int? recipient = isProfessor ? appt.Student?.UserId : appt.ConsultationSlot.Professor?.UserId;
            string who = isProfessor
                ? $"Prof. {appt.ConsultationSlot.Professor?.User?.UserLastName}".Trim()
                : FullName(appt.Student?.User);

            if (recipient > 0)
            {
                await _notificationService.CreateAsync(
                    recipient.Value, appt.AppointmentId,
                    $"{who} asked to move this consultation to {newSlot.ConsultationDate:MMM dd, yyyy} ({Time(newSlot.StartTime)}): {cleanReason}. Please accept or decline.");
            }

            return AppointmentWorkflowResult.Ok();
        }

        // ---------- step 2: the other person answers ----------

        public async Task<AppointmentWorkflowResult> RespondAsync(
            int appointmentId, int userId, bool isProfessor, bool accept)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var appt = await LoadForPartyAsync(appointmentId, userId, isProfessor);
            if (appt?.ConsultationSlot == null)
                return AppointmentWorkflowResult.Fail("Appointment not found.");

            if (appt.AppointmentStatus != AppointmentStatusType.RescheduleRequested)
                return AppointmentWorkflowResult.Fail("There is no reschedule request waiting for an answer.");

            var request = await _context.RescheduleRequests
                .Include(r => r.NewSlot)
                .Where(r => r.AppointmentId == appointmentId && r.Status == RescheduleStatusType.Pending)
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync();

            if (request == null)
                return AppointmentWorkflowResult.Fail("There is no reschedule request waiting for an answer.");

            // The person who ASKED cannot answer their own request
            if (request.RequestedById == userId)
                return AppointmentWorkflowResult.Fail("Please wait for the other person to answer your request.");

            // What status did the appointment have before the request? (Pending or Approved)
            var previous = await _context.AppointmentHistories
                .Where(h => h.AppointmentId == appointmentId && h.NewStatus == AppointmentStatusType.RescheduleRequested)
                .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.HistoryId)
                .Select(h => h.OldStatus)
                .FirstOrDefaultAsync();

            var restored = previous == AppointmentStatusType.Approved
                ? AppointmentStatusType.Approved
                : AppointmentStatusType.Pending;

            string who = isProfessor
                ? $"Prof. {appt.ConsultationSlot.Professor?.User?.UserLastName}".Trim()
                : FullName(appt.Student?.User);

            string message;

            if (accept)
            {
                var error = await ValidateNewSlotAsync(request.NewSlot, appt);
                if (error != null)
                {
                    // The wanted slot is gone. Keep the request open so the other side can still answer later.
                    return AppointmentWorkflowResult.Fail(error + " Decline this request and ask for another time.");
                }

                appt.ConsultationId = request.NewSlotId;
                request.Status = RescheduleStatusType.Accepted;
                message = $"{who} accepted the reschedule. New time: {request.NewSlot!.ConsultationDate:MMM dd, yyyy} ({Time(request.NewSlot.StartTime)}).";
            }
            else
            {
                request.Status = RescheduleStatusType.Declined;
                message = $"{who} declined the reschedule request. Your consultation stays at its original time.";
            }

            appt.AppointmentStatus = restored;
            appt.UpdatedAt = DateTime.UtcNow;

            appt.Remarks.Add(new Remark
            {
                AuthorId = userId,
                Message = accept ? "[Reschedule accepted]" : "[Reschedule declined]",
                CreatedAt = DateTime.UtcNow
            });

            _auditService.RecordStatusChange(appt.AppointmentId, userId, AppointmentStatusType.RescheduleRequested, restored);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            await _notificationService.CreateAsync(request.RequestedById, appt.AppointmentId, message);
            return AppointmentWorkflowResult.Ok();
        }

        // ---------- used by the lists to show "waiting" / "accept or decline" ----------

        public async Task<Dictionary<int, PendingRescheduleInfo>> GetPendingAsync(IEnumerable<int> appointmentIds, int userId)
        {
            var ids = appointmentIds.Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<int, PendingRescheduleInfo>();

            var requests = await _context.RescheduleRequests
                .AsNoTracking()
                .Include(r => r.NewSlot)
                .Include(r => r.RequestedBy)
                .Where(r => ids.Contains(r.AppointmentId) && r.Status == RescheduleStatusType.Pending)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var result = new Dictionary<int, PendingRescheduleInfo>();
            foreach (var r in requests)
            {
                if (result.ContainsKey(r.AppointmentId) || r.NewSlot == null) continue; // newest only
                result[r.AppointmentId] = new PendingRescheduleInfo
                {
                    RequestId = r.RequestId,
                    AppointmentId = r.AppointmentId,
                    RequestedByMe = r.RequestedById == userId,
                    RequestedByName = FullName(r.RequestedBy),
                    NewDate = r.NewSlot.ConsultationDate.Date,
                    NewStart = r.NewSlot.StartTime,
                    NewEnd = r.NewSlot.EndTime,
                    Reason = r.Reason
                };
            }
            return result;
        }
    }
}
