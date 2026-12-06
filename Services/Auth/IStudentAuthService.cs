using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Auth
{
    public interface IStudentAuthService
    {
        Task<AuthOperationResult> RegisterAsync(StudentRegisterViewModel model);
        Task<AuthOperationResult> AuthenticateAsync(StudentLoginViewModel model);
    }
}
