using ConsultEase.Models.Accounts;

namespace ConsultEase.Services.Auth
{
    public interface IPasswordSecurityService
    {
        string HashPassword(User user, string plainPassword);
        bool VerifyPassword(User user, string plainPassword);
    }
}
