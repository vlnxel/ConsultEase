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

        // Data for the professor Overview page: pending requests + today's approved consultations.
        public async Task<ProfessorDashboardViewModel> GetDashboardAsync(int professorUserId, string professorName)
        {
            var model = new ProfessorDashboardViewModel { ProfessorName = professorName };

            var professor = await _context.Professors
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == professorUserId);

            if (professor == null)
                return model;

            model.IsVerified = professor.IsVerified;

            var baseQuery = _context.Appointments
                .AsNoTracking()
                .Include(a => a.ConsultationSlot)
                .Include(a => a.Student)
                    .ThenInclude(s => s!.User)
                .Where(a => a.ConsultationSlot != null && a.ConsultationSlot.ProfessorId == professor.ProfessorId);

            model.PendingRequests = await baseQuery
                .Where(a => a.AppointmentStatus == AppointmentStatusType.Pending)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            model.RescheduleWaitingCount = await _context.RescheduleRequests
                .AsNoTracking()
                .CountAsync(r => r.Status == RescheduleStatusType.Pending
                              && r.RequestedById != professorUserId
                              && r.Appointment != null
                              && r.Appointment.AppointmentStatus == AppointmentStatusType.RescheduleRequested
                              && r.Appointment.ConsultationSlot != null
                              && r.Appointment.ConsultationSlot.ProfessorId == professor.ProfessorId);

            var today = DateTime.Today;
            model.TodayAppointments = (await baseQuery
                    .Where(a => a.AppointmentStatus == AppointmentStatusType.Approved
                             && a.ConsultationSlot!.ConsultationDate.Date == today)
                    .ToListAsync())
                .OrderBy(a => a.ConsultationSlot!.StartTime)
                .ToList();

            return model;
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

            if (appointment.AppointmentStatus != AppointmentStatusType.Pending)
                return AppointmentWorkflowResult.Fail($"Cannot approve an appointment that is already {appointment.AppointmentStatus}.");

            appointment.AppointmentStatus = AppointmentStatusType.Approved;
            appointment.UpdatedAt = DateTime.UtcNow;
            _auditService.RecordStatusChange(appointment.AppointmentId, authorUserId, AppointmentStatusType.Pending, AppointmentStatusType.Approved);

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

            if (appointment.AppointmentStatus != AppointmentStatusType.Pending)
                return AppointmentWorkflowResult.Fail($"Cannot decline an appointment that is already {appointment.AppointmentStatus}.");

            appointment.AppointmentStatus = AppointmentStatusType.Declined;
            appointment.UpdatedAt = DateTime.UtcNow;
            _auditService.RecordStatusChange(appointment.AppointmentId, authorUserId, AppointmentStatusType.Pending, AppointmentStatusType.Declined);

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

        private async Task<int?> ResolveProfessorIdAsync(int professorUserId)
        {
            if (professorUserId <= 0)
                return null;

            var profByUser = await _context.Professors
                .AsNoTracking()
                .Where(p => p.UserId == professorUserId)
                .Select(p => (int?)p.ProfessorId)
                .FirstOrDefaultAsync();

            // Only the UserId -> Professor mapping is valid. (The old fallback matched
            // ProfessorId == UserId, which could point at a DIFFERENT professor's record.)
            return profByUser;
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