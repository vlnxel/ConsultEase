using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Auth
{
    public interface IProfessorAuthService
    {
        Task<AuthOperationResult> AuthenticateAsync(ProfessorLoginViewModel model);
        Task<AuthOperationResult> ChangePasswordAsync(ChangePasswordViewModel model);
    }
}
