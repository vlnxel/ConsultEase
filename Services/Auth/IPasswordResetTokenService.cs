using ConsultEase.Models.Accounts;

namespace ConsultEase.Services.Auth
{
    public sealed record PasswordResetTokenPayload(int UserId, string Email, string PasswordFingerprint);

    public interface IPasswordResetTokenService
    {
        string CreateToken(User user, TimeSpan lifetime);
        PasswordResetTokenPayload? ValidateAndReadToken(string token);
    }
}
