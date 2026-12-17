using System.ComponentModel.DataAnnotations;
using ConsultEase.Services.Auth;

namespace ConsultEase.Models.ViewModels
{
    public class StudentRegisterViewModel
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100)]
        [RegularExpression(PersonNamePolicy.NamePattern, ErrorMessage = PersonNamePolicy.RequirementMessage)]
        public string FirstName { get; set; } = "";

        [StringLength(100)]
        [RegularExpression(PersonNamePolicy.NamePattern, ErrorMessage = PersonNamePolicy.RequirementMessage)]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100)]
        [RegularExpression(PersonNamePolicy.NamePattern, ErrorMessage = PersonNamePolicy.RequirementMessage)]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Student number is required.")]
        [StringLength(15, MinimumLength = 15, ErrorMessage = StudentNumberPolicy.RequirementMessage)]
        [RegularExpression(@"^(202[4-9]|20[3-9]\d)-\d{5}-[Mm][Nn]-0$", ErrorMessage = StudentNumberPolicy.RequirementMessage)]
        public string StudentNumber { get; set; } = "";

        [Required(ErrorMessage = "Section is required.")]
        [StringLength(50)]
        public string SectionName { get; set; } = "";

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$", ErrorMessage = "Password must be at least 8 characters and include uppercase, lowercase, and a number.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Confirm password is required.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }
}
