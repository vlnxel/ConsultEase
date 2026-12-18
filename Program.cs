using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ConsultEase.Data;
using ConsultEase.Services.Admin;
using ConsultEase.Services.Auth;
using ConsultEase.Services.Student;
using ConsultEase.Services.Scheduling;
using ConsultEase.Services.Communication;
using ConsultEase.Services.Appointments;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDataProtection();

// Register the database context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register authentication & auth module abstractions (SOLID / DIP)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("AuthThrottle", httpContext =>
    {
        string partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: partitionKey,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/StudentPortal";
        options.AccessDeniedPath = "/Account/StudentPortal";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                string? userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdValue, out int userId))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var account = await db.Users
                    .AsNoTracking()
                    .Where(u => u.UserId == userId)
                    .Select(u => new { u.UserIsActive, u.UserPassword })
                    .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                if (account is null || !account.UserIsActive)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                string currentPwdTag = Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(account.UserPassword)))[..16];
                string? cookiePwdTag = context.Principal?.FindFirstValue("pwd_tag");

                if (cookiePwdTag is not null && !string.Equals(cookiePwdTag, currentPwdTag, StringComparison.Ordinal))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    });

builder.Services.AddScoped<IDbSeeder, DbSeeder>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ILoginLockoutService, LoginLockoutService>();
builder.Services.AddScoped<IPasswordSecurityService, PasswordSecurityService>();
builder.Services.AddScoped<IStudentSectionLookupService, StudentSectionLookupService>();
builder.Services.AddScoped<IStudentAuthService, StudentAuthService>();
builder.Services.AddScoped<IProfessorAuthService, ProfessorAuthService>();
builder.Services.AddScoped<IAdminAuthService, AdminAuthService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IAdminFacultyService, AdminFacultyService>();
builder.Services.AddScoped<IAdminAcademicService, AdminAcademicService>();
builder.Services.AddScoped<IProfessorScheduleService, ProfessorScheduleService>();
builder.Services.AddScoped<IProfessorAppointmentService, ProfessorAppointmentService>();
builder.Services.AddScoped<IAppointmentAuditService, AppointmentAuditService>();
builder.Services.AddScoped<ConsultEase.Services.Communication.ISystemRatingService, ConsultEase.Services.Communication.SystemRatingService>();
builder.Services.AddScoped<IAdminDashboardNotifier, SignalRAdminDashboardNotifier>();
builder.Services.AddScoped<IRescheduleService, RescheduleService>();
builder.Services.AddSignalR();
builder.Services.AddScoped<IPasswordResetTokenService, PasswordResetTokenService>();
builder.Services.AddScoped<IResetLinkSender, DevelopmentResetLinkSender>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddScoped<IStudentConsultationService, StudentConsultationService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ConsultEase.Services.Appointments.IRemarkService, ConsultEase.Services.Appointments.RemarkService>();
builder.Services.AddScoped<ConsultEase.Services.Scheduling.IUnavailabilityService, ConsultEase.Services.Scheduling.UnavailabilityService>();

var app = builder.Build();

// Seed baseline lookup data safely when database is reachable
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var seeder = scope.ServiceProvider.GetRequiredService<IDbSeeder>();
        await seeder.SeedAsync();
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Database seeding skipped on startup. Ensure migrations are applied.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();

app.MapHub<ConsultEase.Hubs.AdminHub>("/hubs/admin");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
