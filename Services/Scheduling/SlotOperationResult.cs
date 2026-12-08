namespace ConsultEase.Services.Scheduling
{
    public class SlotOperationResult
    {
        public bool Succeeded { get; private init; }
        public string? ErrorMessage { get; private init; }

        public static SlotOperationResult Success() => new() { Succeeded = true };

        public static SlotOperationResult Failure(string errorMessage) =>
            new() { Succeeded = false, ErrorMessage = errorMessage };
    }
}