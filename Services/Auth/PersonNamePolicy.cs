using System.Text.RegularExpressions;

namespace ConsultEase.Services.Auth
{
    public static partial class PersonNamePolicy
    {
        public const string NamePattern = @"^[A-Za-zÀ-ÖØ-öø-ÿ]+(?:[ .'-][A-Za-zÀ-ÖØ-öø-ÿ]+)*\.?$";
        public const string RequirementMessage = "Use letters only (spaces, hyphens, apostrophes, and periods allowed; no numbers or symbols).";

        [GeneratedRegex(NamePattern, RegexOptions.CultureInvariant)]
        private static partial Regex ValidNameRegex();

        [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
        private static partial Regex MultiSpaceRegex();

        public static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return MultiSpaceRegex().Replace(value.Trim(), " ");
        }

        public static bool IsValidRequired(string? value)
        {
            string normalized = Normalize(value);
            return !string.IsNullOrEmpty(normalized) && ValidNameRegex().IsMatch(normalized);
        }

        public static bool IsValidOptional(string? value)
        {
            string normalized = Normalize(value);
            return string.IsNullOrEmpty(normalized) || ValidNameRegex().IsMatch(normalized);
        }
    }
}
