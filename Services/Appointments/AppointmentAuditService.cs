using Microsoft.EntityFrameworkCore;
using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Appointments
{
    public class AppointmentAuditService : IAppointmentAuditService
    {
        private static readonly AppointmentStatusType[] TerminalStatuses =
        {
            AppointmentStatusType.Completed,
            AppointmentStatusType.Declined,
            AppointmentStatusType.CancelledByStudent,
            AppointmentStatusType.CancelledDueToEmergency
        };

        private readonly ApplicationDbContext _context;

        public AppointmentAuditService(ApplicationDbContext context)
        {
            _context = context;
        }

        public void RecordStatusChange(
            int appointmentId,
            int changedByUserId,
            AppointmentStatusType? oldStatus,
            AppointmentStatusType newStatus)
        {
            _context.AppointmentHistories.Add(new AppointmentHistory
            {
                AppointmentId = appointmentId,
                ChangedById = changedByUserId,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                ChangedAt = DateTime.UtcNow
            });
        }

        public async Task<List<AppointmentHistory>> GetHistoryForAppointmentAsync(int appointmentId)
        {
            return await _context.AppointmentHistories
                .AsNoTracking()
                .Include(h => h.ChangedBy)
                .Where(h => h.AppointmentId == appointmentId)
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync();
        }

        public async Task<ConsultationHistoryViewModel> GetHistoryAsync(
            string roleScope,
            int? userId,
            string? statusFilter = null)
        {
            var query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.ConsultationSlot)
                    .ThenInclude(s => s!.Professor)
                        .ThenInclude(p => p!.User)
                .Include(a => a.Student)
                    .ThenInclude(st => st!.User)
                .Include(a => a.Remarks)
                .Where(a => TerminalStatuses.Contains(a.AppointmentStatus));

            if (string.Equals(roleScope, "Student", StringComparison.OrdinalIgnoreCase))
            {
                if (!userId.HasValue)
                    return new ConsultationHistoryViewModel { RoleScope = "Student", StatusFilter = statusFilter };
                query = query.Where(a => a.Student != null && a.Student.UserId == userId.Value);
            }
            else if (string.Equals(roleScope, "Professor", StringComparison.OrdinalIgnoreCase))
            {
                if (!userId.HasValue)
                    return new ConsultationHistoryViewModel { RoleScope = "Professor", StatusFilter = statusFilter };
                query = query.Where(a => a.ConsultationSlot != null
                    && a.ConsultationSlot.Professor != null
                    && a.ConsultationSlot.Professor.UserId == userId.Value);
            }
            else if (!string.Equals(roleScope, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return new ConsultationHistoryViewModel { RoleScope = roleScope, StatusFilter = statusFilter };
            }

            if (!string.IsNullOrWhiteSpace(statusFilter) &&
                !string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<AppointmentStatusType>(statusFilter, ignoreCase: true, out var parsedStatus) &&
                TerminalStatuses.Contains(parsedStatus))
            {
                query = query.Where(a => a.AppointmentStatus == parsedStatus);
            }

            var appointments = await query
                .OrderByDescending(a => a.UpdatedAt ?? a.CreatedAt)
                .ToListAsync();

            var appointmentIds = appointments.Select(a => a.AppointmentId).ToList();
            var histories = await _context.AppointmentHistories
                .AsNoTracking()
                .Include(h => h.ChangedBy)
                .Where(h => appointmentIds.Contains(h.AppointmentId))
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync();

            var historyByAppt = histories
                .GroupBy(h => h.AppointmentId)
                .ToDictionary(g => g.Key, g => g.ToList());

            static string FormatUserName(Models.Accounts.User? u) =>
                u == null ? "Unknown" : $"{u.UserFirstName} {u.UserLastName}".Trim();

            var items = appointments.Select(a =>
            {
                historyByAppt.TryGetValue(a.AppointmentId, out var entries);
                return new ConsultationHistoryItemViewModel
                {
                    AppointmentId = a.AppointmentId,
                    AppointmentPurpose = a.AppointmentPurpose,
                    ConsultationDate = a.ConsultationSlot?.ConsultationDate.Date ?? DateTime.MinValue,
                    StartTime = a.ConsultationSlot?.StartTime ?? TimeSpan.Zero,
                    EndTime = a.ConsultationSlot?.EndTime ?? TimeSpan.Zero,
                    FinalStatus = a.AppointmentStatus,
                    StudentName = FormatUserName(a.Student?.User),
                    ProfessorName = FormatUserName(a.ConsultationSlot?.Professor?.User),
                    ProfessorRemarks = a.Remarks
                        .OrderBy(r => r.CreatedAt)
                        .Select(r => r.Message)
                        .ToList(),
                    Transitions = (entries ?? new List<AppointmentHistory>())
                        .Select(h => new ConsultationHistoryEntryViewModel
                        {
                            OldStatus = h.OldStatus,
                            NewStatus = h.NewStatus,
                            ChangedByName = FormatUserName(h.ChangedBy),
                            ChangedAt = h.ChangedAt
                        })
                        .ToList()
                };
            }).ToList();

            return new ConsultationHistoryViewModel
            {
                RoleScope = roleScope,
                StatusFilter = statusFilter,
                Items = items
            };
        }
    }
}
