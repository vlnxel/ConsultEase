namespace ConsultEase.Services.Auth
{
    public static class UniversityEmailPolicy
    {
        public const string StudentEmailDomain = "@iskolarngbayan.pup.edu.ph";
        public const string ProfessorEmailDomain = "@pup.edu.ph";

        public static string NormalizeEmail(string? email) =>
            (email ?? string.Empty).Trim().ToLowerInvariant();

        public static bool IsValidStudentEmail(string? email)
        {
            string normalized = NormalizeEmail(email);
            int atIndex = normalized.IndexOf('@');
            return atIndex > 0 &&
                   normalized.EndsWith(StudentEmailDomain, StringComparison.Ordinal);
        }

        public static bool IsValidProfessorEmail(string? email)
        {
            string normalized = NormalizeEmail(email);
            int atIndex = normalized.IndexOf('@');
            return atIndex > 0 &&
                   normalized.EndsWith(ProfessorEmailDomain, StringComparison.Ordinal);
        }
    }
}
