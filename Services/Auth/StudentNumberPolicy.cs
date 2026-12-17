using System.Text.RegularExpressions;

namespace ConsultEase.Services.Auth
{
    public static partial class StudentNumberPolicy
    {
        public const int MinYear = 2024;
        public const string FormatPattern = @"^(\d{4})-(\d{5})-MN-0$";
        public const string RequirementMessage = "Use a valid PUP student number (e.g., 2025-00XXX-MN-0, year 2024 or later).";

        [GeneratedRegex(FormatPattern, RegexOptions.CultureInvariant)]
        private static partial Regex StudentNumberRegex();

        public static string Normalize(string? studentNumber) =>
            (studentNumber ?? string.Empty).Trim().ToUpperInvariant();

        public static bool IsValid(string? studentNumber)
        {
            string normalized = Normalize(studentNumber);
            Match match = StudentNumberRegex().Match(normalized);
            if (!match.Success)
            {
                return false;
            }

            if (!int.TryParse(match.Groups[1].Value, out int year))
            {
                return false;
            }

            int maxYear = DateTime.UtcNow.Year;
            return year >= MinYear && year <= maxYear;
        }
    }
}
