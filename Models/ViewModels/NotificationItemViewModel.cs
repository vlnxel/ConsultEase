namespace ConsultEase.Models.ViewModels
{
    public class NotificationItemViewModel
    {
        public int NotificationId { get; set; }
        public int AppointmentId { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public string AppointmentPurpose { get; set; } = string.Empty;
    }
}
