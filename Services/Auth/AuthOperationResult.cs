using ConsultEase.Models.Accounts;

namespace ConsultEase.Services.Auth
{
    public class AuthOperationResult
    {
        public bool Succeeded { get; private init; }
        public string? ErrorMessage { get; private init; }
        public string? FieldName { get; private init; }
        public User? User { get; private init; }

        public static AuthOperationResult Success(User user) =>
            new() { Succeeded = true, User = user };

        public static AuthOperationResult Failure(string errorMessage, string? fieldName = null) =>
            new() { Succeeded = false, ErrorMessage = errorMessage, FieldName = fieldName };
    }
}
