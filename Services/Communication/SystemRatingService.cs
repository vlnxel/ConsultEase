using ConsultEase.Data;
using ConsultEase.Models.Communication;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Communication
{
    public class SystemRatingService : ISystemRatingService
    {
        private readonly ApplicationDbContext _context;

        public SystemRatingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string? ErrorMessage)> SubmitRatingAsync(
            int studentUserId,
            int appointmentId,
            int score,
            string? feedback)
        {
            if (score < 1 || score > 5)
                return (false, "Rating must be between 1 and 5 stars.");

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == studentUserId);

            if (student == null)
                return (false, "Student profile not found.");

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId && a.StudentId == student.StudentId);

            if (appointment == null)
                return (false, "Appointment not found.");

            if (appointment.AppointmentStatus != AppointmentStatusType.Completed)
                return (false, "You can only rate the system after a consultation is completed.");

            bool alreadyRated = await _context.SystemRatings
                .AnyAsync(r => r.AppointmentId == appointmentId && r.StudentId == student.StudentId);

            if (alreadyRated)
                return (false, "You have already submitted a system rating for this consultation.");

            var rating = new SystemRating
            {
                AppointmentId = appointmentId,
                StudentId = student.StudentId,
                RatingScore = score,
                Feedback = string.IsNullOrWhiteSpace(feedback) ? null : (feedback.Trim().Length > 500 ? feedback.Trim()[..500] : feedback.Trim()),
                CreatedAt = DateTime.UtcNow
            };

            _context.SystemRatings.Add(rating);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Unique index hit: a double-click already saved this rating
                return (false, "You have already submitted a system rating for this consultation.");
            }

            return (true, null);
        }

        public async Task<HashSet<int>> GetRatedAppointmentIdsAsync(int studentUserId)
        {
            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == studentUserId);

            if (student == null)
                return new HashSet<int>();

            var ids = await _context.SystemRatings
                .AsNoTracking()
                .Where(r => r.StudentId == student.StudentId)
                .Select(r => r.AppointmentId)
                .ToListAsync();

            return ids.ToHashSet();
        }

        public async Task<AdminSystemRatingsViewModel> GetAdminRatingsAsync()
        {
            var ratings = await _context.SystemRatings
                .AsNoTracking()
                .Include(r => r.Student)
                    .ThenInclude(s => s!.User)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new SystemRatingItemViewModel
                {
                    RatingId = r.RatingId,
                    AppointmentId = r.AppointmentId,
                    StudentName = r.Student != null && r.Student.User != null
                        ? $"{r.Student.User.UserFirstName} {r.Student.User.UserLastName}"
                        : "Unknown Student",
                    StudentNumber = r.Student != null ? r.Student.StudentNumber : "—",
                    RatingScore = r.RatingScore,
                    Feedback = r.Feedback,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            int total = ratings.Count;
            double avg = total > 0 ? Math.Round(ratings.Average(r => (double)r.RatingScore), 1) : 0.0;

            return new AdminSystemRatingsViewModel
            {
                AverageRating = avg,
                TotalRatings = total,
                Ratings = ratings
            };
        }
    }
}
