using ConsultEase.Models.Accounts;
using Microsoft.AspNetCore.Identity;

namespace ConsultEase.Services.Auth
{
    public class PasswordSecurityService : IPasswordSecurityService
    {
        private readonly PasswordHasher<User> _passwordHasher = new();

        public string HashPassword(User user, string plainPassword)
        {
            return _passwordHasher.HashPassword(user, plainPassword);
        }

        public bool VerifyPassword(User user, string plainPassword)
        {
            var result = _passwordHasher.VerifyHashedPassword(user, user.UserPassword, plainPassword);
            return result == PasswordVerificationResult.Success ||
                   result == PasswordVerificationResult.SuccessRehashNeeded;
        }
    }
}
