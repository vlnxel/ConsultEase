using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Communication;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Appointments
{
    public class RemarkService : IRemarkService
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;

        public RemarkService(ApplicationDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<RemarkThreadViewModel?> GetThreadAsync(int appointmentId, int currentUserId, bool isProfessor)
        {
            var appt = await _context.Appointments
                .Include(a => a.Student).ThenInclude(s => s!.User)
                .Include(a => a.ConsultationSlot).ThenInclude(cs => cs!.Professor).ThenInclude(p => p!.User)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appt == null) return null;

            var professor = appt.ConsultationSlot?.Professor;

            // Authorization check: only the student or professor on this appointment can view its remarks
            bool isOwner = isProfessor
                ? professor?.UserId == currentUserId
                : appt.Student?.UserId == currentUserId;

            if (!isOwner) return null;

            var remarks = await _context.Remarks
                .Where(r => r.AppointmentId == appointmentId)
                .Include(r => r.Author)
                .OrderBy(r => r.CreatedAt)
                .ToListAsync();

            return new RemarkThreadViewModel
            {
                AppointmentId = appt.AppointmentId,
                AppointmentPurpose = appt.AppointmentPurpose,
                AppointmentStatus = appt.AppointmentStatus,
                StudentName = appt.Student?.User != null
                    ? $"{appt.Student.User.UserFirstName} {appt.Student.User.UserLastName}".Trim()
                    : $"Student #{appt.StudentId}",
                ProfessorName = professor?.User != null
                    ? $"{professor.User.UserFirstName} {professor.User.UserLastName}".Trim()
                    : (professor != null ? $"Professor #{professor.ProfessorId}" : "Professor"),
                Remarks = remarks.Select(r => new RemarkItemViewModel
                {
                    RemarkId = r.RemarkId,
                    AuthorId = r.AuthorId,
                    AuthorName = r.Author != null
                        ? $"{r.Author.UserFirstName} {r.Author.UserLastName}".Trim()
                        : "User",
                    AuthorRole = r.AuthorId == professor?.UserId ? "Professor" : "Student",
                    Message = r.Message,
                    CreatedAt = r.CreatedAt,
                    IsCurrentUser = r.AuthorId == currentUserId
                }).ToList()
            };
        }

        public async Task<(bool Success, string? Error)> AddRemarkAsync(int appointmentId, int authorUserId, bool isProfessor, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return (false, "Message cannot be empty.");

            var appt = await _context.Appointments
                .Include(a => a.Student).ThenInclude(s => s!.User)
                .Include(a => a.ConsultationSlot).ThenInclude(cs => cs!.Professor).ThenInclude(p => p!.User)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appt == null)
                return (false, "Appointment not found.");

            var professor = appt.ConsultationSlot?.Professor;

            bool isOwner = isProfessor
                ? professor?.UserId == authorUserId
                : appt.Student?.UserId == authorUserId;

            if (!isOwner)
                return (false, "You do not have permission to post on this appointment.");

            var trimmed = message.Trim();

            _context.Remarks.Add(new Remark
            {
                AppointmentId = appointmentId,
                AuthorId = authorUserId,
                Message = trimmed,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            // Notify the other party in the conversation
            int? recipientUserId = isProfessor
                ? appt.Student?.UserId
                : professor?.UserId;

            if (recipientUserId.HasValue)
            {
                string senderLabel = isProfessor
                    ? $"Prof. {professor?.User?.UserLastName}".Trim()
                    : $"{appt.Student?.User?.UserFirstName} {appt.Student?.User?.UserLastName}".Trim();

                string preview = trimmed.Length > 80 ? trimmed[..80] + "..." : trimmed;
                await _notificationService.CreateAsync(
                    recipientUserId.Value,
                    appointmentId,
                    $"New remark from {senderLabel}: \"{preview}\""
                );
            }

            return (true, null);
        }
    }
}