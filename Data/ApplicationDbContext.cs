using Microsoft.EntityFrameworkCore;
using ConsultEase.Models.Accounts;
using ConsultEase.Models.Appointments;
using ConsultEase.Models.Communication;
using ConsultEase.Models.Courses;
using ConsultEase.Models.Scheduling;

namespace ConsultEase.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> 
        options) : base(options)
        {
        }

        // Accounts
        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<StudentSection> StudentSections { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Professor> Professors { get; set; }

        // Courses
        public DbSet<Course> Courses { get; set; }
        public DbSet<ProfessorCourse> ProfessorCourses { get; set; }

        // Scheduling
        public DbSet<ConsultationSlot> ConsultationSlots { get; set; }
        public DbSet<ProfessorUnavailability> ProfessorUnavailabilities { get; set; }

        // Appointments
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<AppointmentHistory> AppointmentHistories { get; set; }
        public DbSet<Remark> Remarks { get; set; }
        public DbSet<RescheduleRequest> RescheduleRequests { get; set; }

        // Communication
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<SystemRating> SystemRatings { get; set; }

     protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Prevent multiple cascade delete paths in SQL Server
    foreach (var relationship in modelBuilder.Model.GetEntityTypes()
        .SelectMany(e => e.GetForeignKeys()))
    {
        relationship.DeleteBehavior = DeleteBehavior.Restrict;
    }

    // One system rating per student per appointment (stops double-click duplicates in the database itself)
    modelBuilder.Entity<SystemRating>()
        .HasIndex(r => new { r.AppointmentId, r.StudentId })
        .IsUnique();
}

    }
}
