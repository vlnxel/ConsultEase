using Microsoft.EntityFrameworkCore;
using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Communication;

namespace ConsultEase.Services.Appointments
{
    public class ProfessorAppointmentService : IProfessorAppointmentService
    {
        private static readonly AppointmentStatusType[] ActiveSeatStatuses =
        {
            AppointmentStatusType.Pending,
            AppointmentStatusType.Approved,
            AppointmentStatusType.Rescheduled
        };

        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly IAppointmentAuditService _auditService;

        public ProfessorAppointmentService(
            ApplicationDbContext context,
            INotificationService notificationService,
            IAppointmentAuditService auditService)
        {
            _context = context;
            _notificationService = notificationService;
            _auditService = auditService;
        }

        public async Task<ProfessorDashboardViewModel> GetDashboardAsync(int userId, string professorName)
        {
            var vm = new ProfessorDashboardViewModel
            {
                ProfessorName = professorName,
                IsVerified = false
            };

            var professorId = await ResolveProfessorIdAsync(userId);
            if (professorId == null)
                return vm;

            var isVerified = await _context.Professors
                .AsNoTracking()
                .Where(p => p.ProfessorId == professorId.Value)
                .Select(p => (bool?)p.IsVerified)
                .FirstOrDefaultAsync();

            vm.IsVerified = isVerified ?? false;

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            vm.PendingRequests = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.ConsultationSlot)
                .Include(a => a.Student)
                    .ThenInclude(s => s!.User)
                .Where(a => a.ConsultationSlot != null
                         && a.ConsultationSlot.ProfessorId == professorId.Value
                         && a.AppointmentStatus == AppointmentStatusType.Pending)
                .OrderBy(a => a.ConsultationSlot!.ConsultationDate)
                .ThenBy(a => a.ConsultationSlot!.StartTime)
                .ThenBy(a => a.CreatedAt)
                .ToListAsync();

            vm.TodayAppointments = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.ConsultationSlot)
                .Include(a => a.Student)
                    .ThenInclude(s => s!.User)
                .Where(a => a.ConsultationSlot != null
                         && a.ConsultationSlot.ProfessorId == professorId.Value
                         && a.AppointmentStatus == AppointmentStatusType.Approved
                         && a.ConsultationSlot.ConsultationDate >= today
                         && a.ConsultationSlot.ConsultationDate < tomorrow)
                .OrderBy(a => a.ConsultationSlot!.StartTime)
                .ToListAsync();

            vm.RescheduleWaitingCount = await _context.RescheduleRequests
                .AsNoTracking()
                .CountAsync(r => r.Status == RescheduleStatusType.Pending
                              && r.Appointment != null
                              && r.Appointment.ConsultationSlot != null
                              && r.Appointment.ConsultationSlot.ProfessorId == professorId.Value);

            return vm;
        }

        public async Task<List<Appointment>> GetProfessorAppointmentsAsync(
            int professorUserId,
            AppointmentStatusType? statusFilter = null)
        {
            var professorId = await ResolveProfessorIdAsync(professorUserId);
            if (professorId == null)
                return new List<Appointment>();

            var query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.ConsultationSlot)
                .Include(a => a.Student)
                    .ThenInclude(s => s!.User)
                .Where(a => a.ConsultationSlot != null && a.ConsultationSlot.ProfessorId == professorId.Value);

            if (statusFilter.HasValue)
            {
                query = query.Where(a => a.AppointmentStatus == statusFilter.Value);
            }

            return await query
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        public async Task<AppointmentWorkflowResult> ApproveAsync(
            int appointmentId,
            int professorUserId,
            int authorUserId,
            string? note = null)
        {
            var appointment = await LoadOwnedAppointmentAsync(appointmentId, professorUserId);
            if (appointment == null)
                return AppointmentWorkflowResult.Fail("Consultation request not found.");

            if (appointment.AppointmentStatus != AppointmentStatusType.Pending &&
                appointment.AppointmentStatus != AppointmentStatusType.Rescheduled)
                return AppointmentWorkflowResult.Fail($"Cannot approve an appointment that is already {appointment.AppointmentStatus}.");

            var previousStatus = appointment.AppointmentStatus;
            appointment.AppointmentStatus = AppointmentStatusType.Approved;
            appointment.UpdatedAt = DateTime.UtcNow;
            _auditService.RecordStatusChange(appointment.AppointmentId, authorUserId, previousStatus, AppointmentStatusType.Approved);

            if (!string.IsNullOrWhiteSpace(note))
            {
                appointment.Remarks.Add(new Remark
                {
                    AuthorId = authorUserId,
                    Message = $"[Approved] {note.Trim()}",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            if (appointment.Student?.UserId > 0)
            {
                var msg = string.IsNullOrWhiteSpace(note)
                    ? "Your consultation appointment has been approved."
                    : $"Your consultation appointment has been approved: {note.Trim()}";

                await _notificationService.CreateAsync(appointment.Student.UserId, appointment.AppointmentId, msg);
            }

            return AppointmentWorkflowResult.Ok();
        }

        public async Task<AppointmentWorkflowResult> DeclineAsync(
            int appointmentId,
            int professorUserId,
            int authorUserId,
            string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return AppointmentWorkflowResult.Fail("Please provide a reason when declining a consultation request.");

            var appointment = await LoadOwnedAppointmentAsync(appointmentId, professorUserId);
            if (appointment == null)
                return AppointmentWorkflowResult.Fail("Consultation request not found.");

            if (appointment.AppointmentStatus != AppointmentStatusType.Pending &&
                appointment.AppointmentStatus != AppointmentStatusType.Rescheduled)
                return AppointmentWorkflowResult.Fail($"Cannot decline an appointment that is already {appointment.AppointmentStatus}.");

            var previousStatus = appointment.AppointmentStatus;
            appointment.AppointmentStatus = AppointmentStatusType.Declined;
            appointment.UpdatedAt = DateTime.UtcNow;
            _auditService.RecordStatusChange(appointment.AppointmentId, authorUserId, previousStatus, AppointmentStatusType.Declined);

            appointment.Remarks.Add(new Remark
            {
                AuthorId = authorUserId,
                Message = $"[Declined] {reason.Trim()}",
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            if (appointment.Student?.UserId > 0)
            {
                await _notificationService.CreateAsync(
                    appointment.Student.UserId,
                    appointment.AppointmentId,
                    $"Your consultation appointment was declined: {reason.Trim()}");
            }

            return AppointmentWorkflowResult.Ok();
        }

        public async Task<AppointmentWorkflowResult> CompleteAsync(
            int appointmentId,
            int professorUserId,
            int authorUserId)
        {
            var appointment = await LoadOwnedAppointmentAsync(appointmentId, professorUserId);
            if (appointment == null)
                return AppointmentWorkflowResult.Fail("Consultation request not found.");

            if (appointment.AppointmentStatus != AppointmentStatusType.Approved)
                return AppointmentWorkflowResult.Fail("Only approved appointments can be marked as completed.");

            appointment.AppointmentStatus = AppointmentStatusType.Completed;
            appointment.UpdatedAt = DateTime.UtcNow;
            _auditService.RecordStatusChange(appointment.AppointmentId, authorUserId, AppointmentStatusType.Approved, AppointmentStatusType.Completed);

            await _context.SaveChangesAsync();

            if (appointment.Student?.UserId > 0)
            {
                await _notificationService.CreateAsync(
                    appointment.Student.UserId,
                    appointment.AppointmentId,
                    "Your consultation appointment has been marked as completed.");
            }

            return AppointmentWorkflowResult.Ok();
        }

        public async Task<AppointmentWorkflowResult> RescheduleAsync(
            int appointmentId,
            int professorUserId,
            int authorUserId,
            int newSlotId,
            string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return AppointmentWorkflowResult.Fail("Please provide a reason for rescheduling.");

            var professorId = await ResolveProfessorIdAsync(professorUserId);
            if (professorId == null)
                return AppointmentWorkflowResult.Fail("Professor account not found.");

            var appointment = await LoadOwnedAppointmentAsync(appointmentId, professorUserId);
            if (appointment == null)
                return AppointmentWorkflowResult.Fail("Consultation request not found.");

            if (appointment.AppointmentStatus != AppointmentStatusType.Pending &&
                appointment.AppointmentStatus != AppointmentStatusType.Approved &&
                appointment.AppointmentStatus != AppointmentStatusType.Rescheduled)
            {
                return AppointmentWorkflowResult.Fail($"Cannot reschedule an appointment that is already {appointment.AppointmentStatus}.");
            }

            if (appointment.ConsultationId == newSlotId)
                return AppointmentWorkflowResult.Fail("Please select a different consultation slot.");

            var newSlot = await _context.ConsultationSlots
                .Include(s => s.Appointments)
                .FirstOrDefaultAsync(s => s.ConsultationId == newSlotId && s.ProfessorId == professorId.Value);

            if (newSlot == null)
                return AppointmentWorkflowResult.Fail("Selected consultation slot not found.");

            if (newSlot.IsClosed)
                return AppointmentWorkflowResult.Fail("The selected consultation slot is closed.");

            if (newSlot.ConsultationDate.Date + newSlot.StartTime <= DateTime.Now)
                return AppointmentWorkflowResult.Fail("New consultation slot must be in the future.");

            var activeCount = newSlot.Appointments.Count(a => ActiveSeatStatuses.Contains(a.AppointmentStatus));

            if (activeCount >= newSlot.MaxStudents)
                return AppointmentWorkflowResult.Fail("The selected consultation slot is already full.");

            var oldStatus = appointment.AppointmentStatus;

            appointment.ConsultationId = newSlot.ConsultationId;
            appointment.AppointmentStatus = AppointmentStatusType.Rescheduled;
            appointment.UpdatedAt = DateTime.UtcNow;

            appointment.Remarks.Add(new Remark
            {
                AuthorId = authorUserId,
                Message = $"[Rescheduled] {reason.Trim()}",
                CreatedAt = DateTime.UtcNow
            });

            _context.RescheduleRequests.Add(new RescheduleRequest
            {
                AppointmentId = appointment.AppointmentId,
                RequestedById = authorUserId,
                NewSlotId = newSlot.ConsultationId,
                Reason = reason.Trim(),
                Status = RescheduleStatusType.Accepted,
                CreatedAt = DateTime.UtcNow
            });

            _context.AppointmentHistories.Add(new AppointmentHistory
            {
                AppointmentId = appointment.AppointmentId,
                ChangedById = authorUserId,
                OldStatus = oldStatus,
                NewStatus = AppointmentStatusType.Rescheduled,
                ChangedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            if (appointment.Student?.UserId > 0)
            {
                await _notificationService.CreateAsync(
                    appointment.Student.UserId,
                    appointment.AppointmentId,
                    $"Your consultation appointment was rescheduled to {newSlot.ConsultationDate:MMM dd, yyyy} ({newSlot.StartTime:hh\\:mm}): {reason.Trim()}");
            }

            return AppointmentWorkflowResult.Ok();
        }

        private async Task<int?> ResolveProfessorIdAsync(int professorUserId)
        {
            if (professorUserId <= 0)
                return null;

            var profByUser = await _context.Professors
                .AsNoTracking()
                .Where(p => p.UserId == professorUserId)
                .Select(p => (int?)p.ProfessorId)
                .FirstOrDefaultAsync();

            if (profByUser.HasValue)
                return profByUser.Value;

            var profById = await _context.Professors
                .AsNoTracking()
                .Where(p => p.ProfessorId == professorUserId)
                .Select(p => (int?)p.ProfessorId)
                .FirstOrDefaultAsync();

            return profById;
        }

        private async Task<Appointment?> LoadOwnedAppointmentAsync(int appointmentId, int professorUserId)
        {
            var professorId = await ResolveProfessorIdAsync(professorUserId);
            if (professorId == null)
                return null;

            return await _context.Appointments
                .Include(a => a.ConsultationSlot)
                .Include(a => a.Student)
                .FirstOrDefaultAsync(a =>
                    a.AppointmentId == appointmentId &&
                    a.ConsultationSlot != null &&
                    a.ConsultationSlot.ProfessorId == professorId.Value);
        }
    }
}
    