using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Auth
{
    public interface IAdminAuthService
    {
        Task<AuthOperationResult> AuthenticateAsync(AdminLoginViewModel model);
    }
}
