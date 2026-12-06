namespace ConsultEase.Services.Auth
{
    public static class StrongPasswordPolicy
    {
        public const int MinLength = 8;
        public const string RequirementMessage =
            "Password must be at least 8 characters and include uppercase, lowercase, and a number.";

        public static bool IsStrongPassword(string? password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < MinLength)
            {
                return false;
            }

            bool hasUpper = password.Any(char.IsUpper);
            bool hasLower = password.Any(char.IsLower);
            bool hasDigit = password.Any(char.IsDigit);

            return hasUpper && hasLower && hasDigit;
        }
    }
}
