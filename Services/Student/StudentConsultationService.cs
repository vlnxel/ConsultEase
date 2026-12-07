using ConsultEase.Data;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;
using ConsultEase.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Services.Student
{
    public class StudentConsultationService : IStudentConsultationService
    {
        private readonly ApplicationDbContext _context;

        public StudentConsultationService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Feature #2: Search & filter verified professors
        public async Task<ProfessorSearchViewModel> SearchProfessorsAsync(string? searchQuery, int? courseId)
        {
            var normalizedSearch = searchQuery?.Trim().ToLower();

            // Retrieve all active courses for the filter dropdown
            var courseOptions = await _context.Courses
                .Where(c => c.CourseIsActive)
                .OrderBy(c => c.CourseCode)
                .Select(c => new CourseOptionItem
                {
                    CourseId = c.CourseId,
                    DisplayText = $"{c.CourseCode} - {c.CourseName}"
                })
                .ToListAsync();

            // Base query: only include verified professors with active user accounts
            var professorsQuery = _context.Professors
                .Include(p => p.User)
                .Where(p => p.IsVerified && p.User != null && p.User.UserIsActive);

            // Filter by selected course if provided
            if (courseId.HasValue && courseId.Value > 0)
            {
                professorsQuery = professorsQuery.Where(p =>
                    _context.ProfessorCourses.Any(pc =>
                        pc.ProfessorId == p.ProfessorId &&
                        pc.CourseId == courseId.Value));
            }

            // Search by professor name, faculty number, or course code/name
            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                professorsQuery = professorsQuery.Where(p =>
                    p.FacultyNumber.ToLower().Contains(normalizedSearch) ||
                    p.User!.UserFirstName.ToLower().Contains(normalizedSearch) ||
                    p.User!.UserLastName.ToLower().Contains(normalizedSearch) ||
                    (p.User!.UserFirstName + " " + p.User!.UserLastName).ToLower().Contains(normalizedSearch) ||
                    _context.ProfessorCourses.Any(pc =>
                        pc.ProfessorId == p.ProfessorId &&
                        pc.Course != null &&
                        (pc.Course.CourseCode.ToLower().Contains(normalizedSearch) ||
                         pc.Course.CourseName.ToLower().Contains(normalizedSearch))));
            }

            var matchingProfessors = await professorsQuery
                .OrderBy(p => p.User!.UserLastName)
                .ThenBy(p => p.User!.UserFirstName)
                .ToListAsync();

            var professorIds = matchingProfessors.Select(p => p.ProfessorId).ToList();

            // Fetch active courses assigned to each matching professor
            var profCoursesLookup = await _context.ProfessorCourses
                .Include(pc => pc.Course)
                .Where(pc => professorIds.Contains(pc.ProfessorId) && pc.Course != null && pc.Course.CourseIsActive)
                .Select(pc => new
                {
                    pc.ProfessorId,
                    CourseLabel = $"{pc.Course!.CourseCode} - {pc.Course.CourseName}"
                })
                .Distinct()
                .ToListAsync();

            var results = matchingProfessors.Select(p =>
            {
                var middleInitial = string.IsNullOrWhiteSpace(p.User?.UserMiddleName)
                    ? string.Empty
                    : $" {p.User.UserMiddleName[0]}.";

                return new ProfessorDirectoryItem
                {
                    ProfessorId = p.ProfessorId,
                    FullName = $"{p.User?.UserFirstName}{middleInitial} {p.User?.UserLastName}".Trim(),
                    FacultyNumber = p.FacultyNumber,
                    Email = p.User?.UserEmail ?? string.Empty,
                    Courses = profCoursesLookup
                        .Where(pc => pc.ProfessorId == p.ProfessorId)
                        .Select(pc => pc.CourseLabel)
                        .OrderBy(label => label)
                        .ToList()
                };
            }).ToList();

            return new ProfessorSearchViewModel
            {
                SearchQuery = searchQuery,
                SelectedCourseId = courseId,
                CourseOptions = courseOptions,
                Professors = results
            };
        }

        // Feature #4: Date & time slot selection for a chosen professor
        public async Task<SlotSelectionViewModel?> GetSlotSelectionAsync(int professorId, DateTime? selectedDate)
        {
            // Fetch verified and active professor details
            var professor = await _context.Professors
                .Include(p => p.User)
                .FirstOrDefaultAsync(p =>
                    p.ProfessorId == professorId &&
                    p.IsVerified &&
                    p.User != null &&
                    p.User.UserIsActive);

            if (professor == null || professor.User == null)
            {
                return null;
            }

            var todayStart = DateTime.Today;

            // Fetch upcoming dates marked unavailable by the professor
            var unavailableDatesRaw = await _context.ProfessorUnavailabilities
                .Where(u => u.ProfessorId == professorId && u.DateUnavailable >= todayStart)
                .Select(u => u.DateUnavailable)
                .ToListAsync();

            var unavailableDateSet = unavailableDatesRaw
                .Select(d => d.Date)
                .ToHashSet();

            // Fetch upcoming slots with active appointment counts
            var rawSlots = await _context.ConsultationSlots
                .Where(s => s.ProfessorId == professorId && s.ConsultationDate >= todayStart)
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
                    s.MeetingLink,
                    s.RoomLocation,
                    s.IsClosed,
                    ActiveBookingCount = s.Appointments.Count(a => a.AppointmentStatus != AppointmentStatusType.Declined)
                })
                .ToListAsync();

            // Distinct dates with at least one open (non-closed) slot
            var availableDates = rawSlots
                .Where(s => !s.IsClosed)
                .Select(s => s.ConsultationDate.Date)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            var activeDate = selectedDate?.Date;
            if (!activeDate.HasValue && availableDates.Any())
            {
                activeDate = availableDates.First();
            }

            var slotsForDate = activeDate.HasValue
                ? rawSlots
                    .Where(s => s.ConsultationDate.Date == activeDate.Value)
                    .Select(s => new ConsultationSlotOptionItem
                    {
                        ConsultationId = s.ConsultationId,
                        ConsultationDate = s.ConsultationDate.Date,
                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        MaxStudents = s.MaxStudents,
                        BookedCount = s.ActiveBookingCount,
                        ConsultationType = s.ConsultationType,
                        MeetingLink = s.MeetingLink,
                        RoomLocation = s.RoomLocation,
                        IsClosed = s.IsClosed,
                        IsUnavailableByProfessor = unavailableDateSet.Contains(s.ConsultationDate.Date)
                    })
                    .ToList()
                : new List<ConsultationSlotOptionItem>();

            var middleInitial = string.IsNullOrWhiteSpace(professor.User.UserMiddleName)
                ? string.Empty
                : $" {professor.User.UserMiddleName[0]}.";

            return new SlotSelectionViewModel
            {
                ProfessorId = professor.ProfessorId,
                ProfessorName = $"{professor.User.UserFirstName}{middleInitial} {professor.User.UserLastName}".Trim(),
                FacultyNumber = professor.FacultyNumber,
                Email = professor.User.UserEmail,
                SelectedDate = activeDate,
                AvailableDates = availableDates,
                Slots = slotsForDate
            };
        }

        // Feature #5: Load slot summary for appointment request form
        public async Task<AppointmentRequestViewModel?> GetAppointmentRequestAsync(int consultationId)
        {
            var slotInfo = await _context.ConsultationSlots
                .Include(s => s.Professor)
                    .ThenInclude(p => p!.User)
                .Where(s => s.ConsultationId == consultationId)
                .Select(s => new
                {
                    s.ConsultationId,
                    s.ProfessorId,
                    s.ConsultationDate,
                    s.StartTime,
                    s.EndTime,
                    s.MaxStudents,
                    s.ConsultationType,
                    s.MeetingLink,
                    s.RoomLocation,
                    s.IsClosed,
                    ProfessorVerified = s.Professor != null && s.Professor.IsVerified && s.Professor.User != null && s.Professor.User.UserIsActive,
                    FirstName = s.Professor != null && s.Professor.User != null ? s.Professor.User.UserFirstName : string.Empty,
                    MiddleName = s.Professor != null && s.Professor.User != null ? s.Professor.User.UserMiddleName : null,
                    LastName = s.Professor != null && s.Professor.User != null ? s.Professor.User.UserLastName : string.Empty,
                    FacultyNumber = s.Professor != null ? s.Professor.FacultyNumber : string.Empty,
                    ActiveBookingCount = s.Appointments.Count(a => a.AppointmentStatus != AppointmentStatusType.Declined)
                })
                .FirstOrDefaultAsync();

            if (slotInfo == null || !slotInfo.ProfessorVerified)
            {
                return null;
            }

            var isUnavailable = await _context.ProfessorUnavailabilities
                .AnyAsync(u => u.ProfessorId == slotInfo.ProfessorId && u.DateUnavailable.Date == slotInfo.ConsultationDate.Date);

            var remainingSlots = Math.Max(0, slotInfo.MaxStudents - slotInfo.ActiveBookingCount);

            var middleInitial = string.IsNullOrWhiteSpace(slotInfo.MiddleName)
                ? string.Empty
                : $" {slotInfo.MiddleName[0]}.";

            return new AppointmentRequestViewModel
            {
                ConsultationId = slotInfo.ConsultationId,
                ProfessorId = slotInfo.ProfessorId,
                ProfessorName = $"{slotInfo.FirstName}{middleInitial} {slotInfo.LastName}".Trim(),
                FacultyNumber = slotInfo.FacultyNumber,
                ConsultationDate = slotInfo.ConsultationDate.Date,
                StartTime = slotInfo.StartTime,
                EndTime = slotInfo.EndTime,
                ConsultationType = slotInfo.ConsultationType,
                MeetingLink = slotInfo.MeetingLink,
                RoomLocation = slotInfo.RoomLocation,
                MaxStudents = slotInfo.MaxStudents,
                RemainingSlots = isUnavailable || slotInfo.IsClosed ? 0 : remainingSlots
            };
        }

        // Feature #5: Validate and create a new consultation appointment
        public async Task<(bool Success, string? ErrorMessage, int? AppointmentId)> CreateAppointmentAsync(
            AppointmentRequestViewModel model,
            int? studentIdClaim,
            int? userIdClaim,
            string webRootPath)
        {
            // Resolve the Student record from StudentId claim or UserId claim
            Models.Accounts.Student? student = null;

            if (studentIdClaim.HasValue && studentIdClaim.Value > 0)
            {
                student = await _context.Students
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.StudentId == studentIdClaim.Value && s.User != null && s.User.UserIsActive);
            }

            if (student == null && userIdClaim.HasValue && userIdClaim.Value > 0)
            {
                student = await _context.Students
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.UserId == userIdClaim.Value && s.User != null && s.User.UserIsActive);
            }

            if (student == null)
            {
                return (false, "Unable to identify an active student profile for your account.", null);
            }

            // Re-validate slot availability at submission time
            var slot = await _context.ConsultationSlots
                .Include(s => s.Professor)
                    .ThenInclude(p => p!.User)
                .FirstOrDefaultAsync(s => s.ConsultationId == model.ConsultationId);

            if (slot == null || slot.Professor == null || !slot.Professor.IsVerified || slot.Professor.User == null || !slot.Professor.User.UserIsActive)
            {
                return (false, "The selected consultation slot is no longer available.", null);
            }

            if (slot.IsClosed || slot.ConsultationDate.Date < DateTime.Today)
            {
                return (false, "This consultation slot is closed or has already passed.", null);
            }

            var isProfessorUnavailable = await _context.ProfessorUnavailabilities
                .AnyAsync(u => u.ProfessorId == slot.ProfessorId && u.DateUnavailable.Date == slot.ConsultationDate.Date);

            if (isProfessorUnavailable)
            {
                return (false, "The professor is marked unavailable on this date.", null);
            }

            // Prevent duplicate active appointment for the same student and slot
            var alreadyBooked = await _context.Appointments
                .AnyAsync(a =>
                    a.ConsultationId == slot.ConsultationId &&
                    a.StudentId == student.StudentId &&
                    a.AppointmentStatus != AppointmentStatusType.Declined);

            if (alreadyBooked)
            {
                return (false, "You already have an active appointment request for this slot.", null);
            }

            // Check capacity against non-declined appointments
            var activeBookingsCount = await _context.Appointments
                .CountAsync(a =>
                    a.ConsultationId == slot.ConsultationId &&
                    a.AppointmentStatus != AppointmentStatusType.Declined);

            if (activeBookingsCount >= slot.MaxStudents)
            {
                return (false, "This consultation slot is already full.", null);
            }

            // Handle optional attachment upload
            string? savedAttachmentPath = null;
            if (model.AttachmentFile != null && model.AttachmentFile.Length > 0)
            {
                const long maxBytes = 10 * 1024 * 1024; // 10 MB safety limit
                var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".pdf", ".doc", ".docx", ".png", ".jpg", ".jpeg", ".txt"
                };

                var extension = Path.GetExtension(model.AttachmentFile.FileName);
                if (string.IsNullOrWhiteSpace(extension) || !allowedExtensions.Contains(extension))
                {
                    return (false, "Unsupported attachment file type. Allowed: PDF, DOC, DOCX, PNG, JPG, JPEG, TXT.", null);
                }

                if (model.AttachmentFile.Length > maxBytes)
                {
                    return (false, "Attachment file size must not exceed 10 MB.", null);
                }

                var uploadsFolder = Path.Combine(webRootPath, "uploads", "appointments");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                var fullFilePath = Path.Combine(uploadsFolder, uniqueFileName);

                await using var stream = new FileStream(fullFilePath, FileMode.Create);
                await model.AttachmentFile.CopyToAsync(stream);

                savedAttachmentPath = $"/uploads/appointments/{uniqueFileName}";
            }

            var appointment = new Appointment
            {
                ConsultationId = slot.ConsultationId,
                StudentId = student.StudentId,
                AppointmentPurpose = model.AppointmentPurpose.Trim(),
                AttachmentPath = savedAttachmentPath,
                AppointmentStatus = AppointmentStatusType.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return (true, null, appointment.AppointmentId);
        }

        // Feature #9: Retrieve student appointments, statuses, and remarks
        public async Task<MyAppointmentsViewModel> GetStudentAppointmentsAsync(
            int? studentIdClaim,
            int? userIdClaim,
            string? statusFilter)
        {
            Models.Accounts.Student? student = null;

            if (studentIdClaim.HasValue && studentIdClaim.Value > 0)
            {
                student = await _context.Students
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.StudentId == studentIdClaim.Value && s.User != null && s.User.UserIsActive);
            }

            if (student == null && userIdClaim.HasValue && userIdClaim.Value > 0)
            {
                student = await _context.Students
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.UserId == userIdClaim.Value && s.User != null && s.User.UserIsActive);
            }

            if (student == null)
            {
                return new MyAppointmentsViewModel
                {
                    StatusFilter = statusFilter,
                    Appointments = new List<StudentAppointmentItemViewModel>()
                };
            }

            var rawAppointments = await _context.Appointments
                .Include(a => a.ConsultationSlot)
                    .ThenInclude(s => s!.Professor)
                        .ThenInclude(p => p!.User)
                .Include(a => a.Remarks)
                    .ThenInclude(r => r.Author)
                .Where(a => a.StudentId == student.StudentId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(statusFilter) &&
                !string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<AppointmentStatusType>(statusFilter, ignoreCase: true, out var parsedStatus))
            {
                rawAppointments = rawAppointments
                    .Where(a => a.AppointmentStatus == parsedStatus)
                    .ToList();
            }

            var items = rawAppointments.Select(a =>
            {
                var profUser = a.ConsultationSlot?.Professor?.User;
                var profMiddle = string.IsNullOrWhiteSpace(profUser?.UserMiddleName)
                    ? string.Empty
                    : $" {profUser!.UserMiddleName[0]}.";

                var profFullName = profUser != null
                    ? $"{profUser.UserFirstName}{profMiddle} {profUser.UserLastName}".Trim()
                    : "Professor";

                var remarks = a.Remarks
                    .OrderBy(r => r.CreatedAt)
                    .Select(r =>
                    {
                        var authorMiddle = string.IsNullOrWhiteSpace(r.Author?.UserMiddleName)
                            ? string.Empty
                            : $" {r.Author!.UserMiddleName[0]}.";

                        var authorName = r.Author != null
                            ? $"{r.Author.UserFirstName}{authorMiddle} {r.Author.UserLastName}".Trim()
                            : "User";

                        return new AppointmentRemarkItemViewModel
                        {
                            RemarkId = r.RemarkId,
                            AuthorName = authorName,
                            Message = r.Message,
                            CreatedAt = r.CreatedAt
                        };
                    })
                    .ToList();

                return new StudentAppointmentItemViewModel
                {
                    AppointmentId = a.AppointmentId,
                    ProfessorName = profFullName,
                    FacultyNumber = a.ConsultationSlot?.Professor?.FacultyNumber ?? string.Empty,
                    ConsultationDate = a.ConsultationSlot?.ConsultationDate.Date ?? DateTime.MinValue,
                    StartTime = a.ConsultationSlot?.StartTime ?? TimeSpan.Zero,
                    EndTime = a.ConsultationSlot?.EndTime ?? TimeSpan.Zero,
                    ConsultationType = a.ConsultationSlot?.ConsultationType ?? default,
                    RoomLocation = a.ConsultationSlot?.RoomLocation,
                    MeetingLink = a.ConsultationSlot?.MeetingLink,
                    AppointmentPurpose = a.AppointmentPurpose,
                    AttachmentPath = a.AttachmentPath,
                    AppointmentStatus = a.AppointmentStatus,
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt,
                    Remarks = remarks
                };
            }).ToList();

            return new MyAppointmentsViewModel
            {
                StatusFilter = statusFilter,
                Appointments = items
            };
        }
    }
}