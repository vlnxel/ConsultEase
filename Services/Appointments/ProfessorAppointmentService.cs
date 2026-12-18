using Microsoft.EntityFrameworkCore;
using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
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