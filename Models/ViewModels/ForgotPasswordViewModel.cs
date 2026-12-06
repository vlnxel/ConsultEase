using System.ComponentModel.DataAnnotations;

namespace ConsultEase.Models.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Student email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Student email")]
        public string Email { get; set; } = string.Empty;

        public bool RequestSubmitted { get; set; }

        public string? StatusMessage { get; set; }

        public string? PreviewResetUrl { get; set; }
    }
}
