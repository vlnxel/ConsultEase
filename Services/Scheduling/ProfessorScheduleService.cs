using Microsoft.EntityFrameworkCore;
using ConsultEase.Models.Scheduling;
using ConsultEase.Models.ViewModels;
using ConsultEase.Models.Enums;
using ConsultEase.Data;

namespace ConsultEase.Services.Scheduling
{
    public class ProfessorScheduleService : IProfessorScheduleService
    {
        private readonly ApplicationDbContext _context;

        public ProfessorScheduleService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Build the data for the professor's schedule/office hours page.
        public async Task<ProfessorScheduleViewModel> GetScheduleAsync(int userId, string professorName)
        {
            var professor = await _context.Professors
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            var model = new ProfessorScheduleViewModel
            {
                ProfessorName = professorName,
                IsVerified = professor?.IsVerified ?? false
            };

            if (professor is null)
            {
                return model;
            }

            DateTime today = DateTime.Today;

            var slots = await _context.ConsultationSlots
                .AsNoTracking()
                .Where(s => s.ProfessorId == professor.ProfessorId)
                .OrderBy(s => s.ConsultationDate)
                .ThenBy(s => s.StartTime)
                .Select(s => new ProfessorSlotRowViewModel
                {
                    ConsultationId = s.ConsultationId,
                    Date = s.ConsultationDate,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    MaxStudents = s.MaxStudents,
                    Format = s.ConsultationType,
                    RoomLocation = s.RoomLocation,
                    MeetingLink = s.MeetingLink,
                    IsClosed = s.IsClosed,
                    BookedCount = s.Appointments.Count(a =>
                        a.AppointmentStatus == AppointmentStatusType.Pending ||
                        a.AppointmentStatus == AppointmentStatusType.Approved ||
                        a.AppointmentStatus == AppointmentStatusType.Rescheduled ||
                        a.AppointmentStatus == AppointmentStatusType.RescheduleRequested)
                })
                .ToListAsync();

            model.UpcomingSlots = slots.Where(s => s.Date.Date >= today).ToList();
            model.PastSlots = slots
                .Where(s => s.Date.Date < today)
                .OrderByDescending(s => s.Date)
                .ThenByDescending(s => s.StartTime)
                .Take(10)
                .ToList();

            return model;
        }

        // Check every rule and then save the slot if all checks pass. Returns a success/failure result with an error message if failed.
        public async Task<SlotOperationResult> CreateSlotAsync(int userId, CreateSlotInputModel input)
        {
            // Get the professor record for this user
            var professor = await _context.Professors
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (professor is null)
            {
                return SlotOperationResult.Failure("Professor profile not found.");
            }

            // Only verified professors can post slots 
            if (!professor.IsVerified)
            {
                return SlotOperationResult.Failure("Your account is still waiting for admin verification. You can post slots once it is verified.");
            }

            // Recheck the input model for nulls (shouldn't happen if the form is validated, but just in case)
            if (input.ConsultationDate is null || input.StartTime is null ||
                input.EndTime is null || input.MaxStudents is null)
            {
                return SlotOperationResult.Failure("Please fill in the date, time, and max students.");
            }

            DateTime date = input.ConsultationDate.Value.Date;
            TimeSpan start = input.StartTime.Value;
            TimeSpan end = input.EndTime.Value;
            int maxStudents = input.MaxStudents.Value;

            // Time and max students checks
            if (end <= start)
            {
                return SlotOperationResult.Failure("End time must be later than the start time.");
            }

            if (date + start <= DateTime.Now)
            {
                return SlotOperationResult.Failure("You can't post a slot that has already started or passed.");
            }

            if (maxStudents < 1 || maxStudents > 50)
            {
                return SlotOperationResult.Failure("Max students must be between 1 and 50.");
            }

            // For face-to-face slots, require a room location. For online slots, require a meeting link.
            string? room = null;
            string? link = null;

            if (input.ConsultationType == ConsultationFormat.FaceToFace)
            {
                room = input.RoomLocation?.Trim();
                if (string.IsNullOrWhiteSpace(room))
                {
                    return SlotOperationResult.Failure("Please enter the room or office location (e.g., E408).");
                }
            }
            else
            {
                link = input.MeetingLink?.Trim();
                if (string.IsNullOrWhiteSpace(link))
                {
                    return SlotOperationResult.Failure("Please paste the meeting link.");
                }

                // Only accept real http(s) links.
                if (!Uri.TryCreate(link, UriKind.Absolute, out Uri? uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    return SlotOperationResult.Failure("The meeting link must be a valid web address starting with https://");
                }
            }

            // Cannot post a slot on a day that the professor has marked as unavailable
            bool markedUnavailable = await _context.ProfessorUnavailabilities
                .AnyAsync(u => u.ProfessorId == professor.ProfessorId && u.DateUnavailable.Date == date);

            if (markedUnavailable)
            {
                return SlotOperationResult.Failure("You marked this day as unavailable, so you can't post a slot on it.");
            }

            // No overlapping slots on the same day for the same professor
            bool overlaps = await _context.ConsultationSlots.AnyAsync(s =>
                s.ProfessorId == professor.ProfessorId &&
                s.ConsultationDate.Date == date &&
                s.StartTime < end &&
                s.EndTime > start);

            if (overlaps)
            {
                return SlotOperationResult.Failure("This overlaps with another slot you already posted on that day.");
            }

            // All checks passed, so save the new slot (writes to the database)
            _context.ConsultationSlots.Add(new ConsultationSlot
            {
                ProfessorId = professor.ProfessorId,
                ConsultationDate = date,
                StartTime = start,
                EndTime = end,
                MaxStudents = maxStudents,
                ConsultationType = input.ConsultationType,
                RoomLocation = room,
                MeetingLink = link,
                IsClosed = false
            });

            await _context.SaveChangesAsync();
            return SlotOperationResult.Success();
        }

        // Remove a slot from the database, but only if it has no appointments.
        public async Task<SlotOperationResult> DeleteSlotAsync(int userId, int consultationId)
        {
            var professor = await _context.Professors
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (professor is null)
            {
                return SlotOperationResult.Failure("Professor profile not found.");
            }

            var slot = await _context.ConsultationSlots
                .FirstOrDefaultAsync(s => s.ConsultationId == consultationId &&
                                          s.ProfessorId == professor.ProfessorId);

            if (slot is null)
            {
                return SlotOperationResult.Failure("Slot not found.");
            }

            bool hasAppointments = await _context.Appointments
                .AnyAsync(a => a.ConsultationId == slot.ConsultationId);

            if (hasAppointments)
            {
                return SlotOperationResult.Failure("This slot already has student requests, so it can't be deleted. Decline the requests or use \"Request Reschedule\" instead.");
            }

            _context.ConsultationSlots.Remove(slot);
            await _context.SaveChangesAsync();
            return SlotOperationResult.Success();
        }
    }
}