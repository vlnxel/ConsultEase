namespace ConsultEase.Services.Appointments
{
    public class AppointmentWorkflowResult
    {
        public bool Success { get; private set; }
        public string? ErrorMessage { get; private set; }

        private AppointmentWorkflowResult(bool success, string? errorMessage)
        {
            Success = success;
            ErrorMessage = errorMessage;
        }

        public static AppointmentWorkflowResult Ok() => new(true, null);
        public static AppointmentWorkflowResult Fail(string errorMessage) => new(false, errorMessage);
    }
}
