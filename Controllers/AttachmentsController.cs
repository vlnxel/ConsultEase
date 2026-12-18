using System.Security.Claims;
using ConsultEase.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;

namespace ConsultEase.Controllers
{
    // Attachments are stored OUTSIDE wwwroot (App_Data), so they can't be opened by guessing a URL.
    // Only the student who uploaded the file or the professor of that slot can download it.
    [Authorize(Roles = "Student,Professor")]
    public class AttachmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AttachmentsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Download(int appointmentId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
                return Forbid();

            var appt = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Student)
                .Include(a => a.ConsultationSlot).ThenInclude(s => s!.Professor)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appt == null || string.IsNullOrWhiteSpace(appt.AttachmentPath))
                return NotFound();

            bool allowed = User.IsInRole("Professor")
                ? appt.ConsultationSlot?.Professor?.UserId == userId
                : appt.Student?.UserId == userId;

            if (!allowed) return NotFound();   // same answer as "missing" so IDs can't be probed

            // Path.GetFileName stops "../" tricks. Old rows stored "/uploads/appointments/<file>".
            string fileName = Path.GetFileName(appt.AttachmentPath);
            string privatePath = Path.Combine(_environment.ContentRootPath, "App_Data", "uploads", "appointments", fileName);
            string legacyPath = Path.Combine(_environment.WebRootPath, "uploads", "appointments", fileName);
            string? fullPath = System.IO.File.Exists(privatePath) ? privatePath
                             : System.IO.File.Exists(legacyPath) ? legacyPath : null;

            if (fullPath == null) return NotFound();

            new FileExtensionContentTypeProvider().TryGetContentType(fileName, out string? contentType);
            return PhysicalFile(fullPath, contentType ?? "application/octet-stream");
        }
    }
}
