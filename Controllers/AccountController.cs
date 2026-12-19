using System.Text;
using System.Security.Cryptography;
using System.Security.Claims;
using ConsultEase.Models.Accounts;
using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConsultEase.Controllers
{
    public class AccountController : Controller
    {
        private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(10);

        private readonly IStudentAuthService _studentAuthService;
        private readonly IProfessorAuthService _professorAuthService;
        private readonly IAdminAuthService _adminAuthService;
        private readonly IStudentSectionLookupService _sectionLookupService;
        private readonly IPasswordResetService _passwordResetService;

        public AccountController(
            IStudentAuthService studentAuthService,
            IProfessorAuthService professorAuthService,
            IAdminAuthService adminAuthService,
            IStudentSectionLookupService sectionLookupService,
            IPasswordResetService passwordResetService)
        {
            _studentAuthService = studentAuthService;
            _professorAuthService = professorAuthService;
            _adminAuthService = adminAuthService;
            _sectionLookupService = sectionLookupService;
            _passwordResetService = passwordResetService;
        }

        [HttpGet]
        public async Task<IActionResult> StudentPortal(string? tab = null)
        {
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Student"))
            {
                return RedirectToAction("Dashboard", "Student");
            }

            var portalModel = new StudentPortalViewModel
            {
                ActiveTab = string.Equals(tab, "register", StringComparison.OrdinalIgnoreCase)
                    ? "register"
                    : "login",
                AvailableSections = await _sectionLookupService.GetSectionNamesAsync()
            };

            return View(portalModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AuthThrottle")]
        public async Task<IActionResult> StudentLogin(StudentPortalViewModel model)
        {
            model.ActiveTab = "login";
            model.AvailableSections = await _sectionLookupService.GetSectionNamesAsync();

            ClearValidationKeysExceptPrefix(nameof(StudentPortalViewModel.Login));

            if (!ModelState.IsValid)
            {
                return View("StudentPortal", model);
            }

            var result = await _studentAuthService.AuthenticateAsync(model.Login);
            if (!result.Succeeded || result.User is null)
            {
                string key = string.IsNullOrWhiteSpace(result.FieldName)
                    ? ""
                    : $"{nameof(StudentPortalViewModel.Login)}.{result.FieldName}";
                ModelState.AddModelError(key, result.ErrorMessage ?? "Sign in failed.");
                return View("StudentPortal", model);
            }

            await SignInUserAsync(result.User, "Student", model.Login.RememberMe);
            return RedirectToAction("Dashboard", "Student");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AuthThrottle")]
        public async Task<IActionResult> StudentRegister(StudentPortalViewModel model)
        {
            model.ActiveTab = "register";
            model.AvailableSections = await _sectionLookupService.GetSectionNamesAsync();

            ClearValidationKeysExceptPrefix(nameof(StudentPortalViewModel.Register));

            if (!ModelState.IsValid)
            {
                return View("StudentPortal", model);
            }

            var result = await _studentAuthService.RegisterAsync(model.Register);
            if (!result.Succeeded || result.User is null)
            {
                string key = string.IsNullOrWhiteSpace(result.FieldName)
                    ? ""
                    : $"{nameof(StudentPortalViewModel.Register)}.{result.FieldName}";
                ModelState.AddModelError(key, result.ErrorMessage ?? "Registration failed.");
                return View("StudentPortal", model);
            }

            await SignInUserAsync(result.User, "Student", isPersistent: false);
            return RedirectToAction("Dashboard", "Student");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AuthThrottle")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _passwordResetService.RequestResetAsync(
                model.Email,
                token => Url.Action(
                    nameof(ResetPassword),
                    "Account",
                    new { token },
                    Request.Scheme) ?? $"/Account/ResetPassword?token={Uri.EscapeDataString(token)}",
                ResetTokenLifetime);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(ForgotPasswordViewModel.Email), result.Message);
                return View(model);
            }

            model.RequestSubmitted = true;
            model.StatusMessage = result.Message;
            model.PreviewResetUrl = result.PreviewResetUrl;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? token)
        {
            var viewModel = new ResetPasswordViewModel
            {
                Token = token ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(token) || !await _passwordResetService.IsTokenValidAsync(token))
            {
                viewModel.IsTokenValid = false;
                viewModel.TokenErrorMessage = "This password reset link is invalid or has expired.";
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AuthThrottle")]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _passwordResetService.ResetPasswordAsync(model.Token, model.NewPassword);
            if (!result.Succeeded)
            {
                string errorMessage = result.ErrorMessage ?? "Unable to reset password.";
                if (!string.IsNullOrWhiteSpace(result.FieldName))
                {
                    model.IsTokenValid = true;
                    ModelState.AddModelError(result.FieldName, errorMessage);
                }
                else
                {
                    model.IsTokenValid = false;
                    model.TokenErrorMessage = errorMessage;
                    ModelState.AddModelError(string.Empty, errorMessage);
                }
                return View(model);
            }

            TempData["ResetSuccessMessage"] = "Your password has been updated. You can now sign in.";
            return RedirectToAction(nameof(StudentPortal), new { tab = "login" });
        }

        [HttpGet]
        public IActionResult AdminLogin()
        {
            return View(new AdminLoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AuthThrottle")]
        public async Task<IActionResult> AdminLogin(AdminLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _adminAuthService.AuthenticateAsync(model);
            if (!result.Succeeded || result.User is null)
            {
                string key = string.IsNullOrWhiteSpace(result.FieldName)
                    ? string.Empty
                    : result.FieldName;
                ModelState.AddModelError(key, result.ErrorMessage ?? "Sign in failed.");
                return View(model);
            }

            await SignInUserAsync(result.User, "Admin", model.RememberMe);
            return RedirectToAction("Index", "Admin");
        }

        [HttpGet]
        public IActionResult ProfessorLogin()
        {
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Professor"))
            {
                return RedirectToAction("Index", "Professor");
            }

            return View(new ProfessorLoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AuthThrottle")]
        public async Task<IActionResult> ProfessorLogin(ProfessorLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _professorAuthService.AuthenticateAsync(model);
            if (!result.Succeeded || result.User is null)
            {
                string key = string.IsNullOrWhiteSpace(result.FieldName)
                    ? string.Empty
                    : result.FieldName;
                ModelState.AddModelError(key, result.ErrorMessage ?? "Sign in failed.");
                return View(model);
            }

            await SignInUserAsync(result.User, "Professor", model.RememberMe);
            return RedirectToAction("Index", "Professor");
        }

        [Authorize(Roles = "Professor")]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [Authorize(Roles = "Professor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AuthThrottle")]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _professorAuthService.ChangePasswordAsync(model);
            if (!result.Succeeded)
            {
                string key = string.IsNullOrWhiteSpace(result.FieldName)
                    ? string.Empty
                    : result.FieldName;
                ModelState.AddModelError(key, result.ErrorMessage ?? "Password change failed.");
                return View(model);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["ProfessorStatusMessage"] = "Your password has been updated. Please sign in with your new password.";
            return RedirectToAction(nameof(ProfessorLogin));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        private void ClearValidationKeysExceptPrefix(string allowedPrefix)
        {
            var keysToRemove = ModelState.Keys
                .Where(k => !string.IsNullOrEmpty(k) && !k.StartsWith(allowedPrefix + ".", StringComparison.Ordinal))
                .ToList();

            foreach (var key in keysToRemove)
            {
                ModelState.Remove(key);
            }
        }

        private async Task SignInUserAsync(User user, string roleName, bool isPersistent)
        {
            string fullName = string.IsNullOrWhiteSpace(user.UserMiddleName)
                ? $"{user.UserFirstName} {user.UserLastName}"
                : $"{user.UserFirstName} {user.UserMiddleName} {user.UserLastName}";

            string pwdTag = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(user.UserPassword)))[..16];

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, fullName),
                new(ClaimTypes.Email, user.UserEmail),
                new(ClaimTypes.Role, roleName),
                new("pwd_tag", pwdTag)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = isPersistent
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProperties);
        }
    }
}
