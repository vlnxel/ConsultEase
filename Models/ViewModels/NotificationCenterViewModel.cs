namespace ConsultEase.Models.ViewModels
{
    public class NotificationCenterViewModel
    {
        public int UnreadCount { get; set; }
        public List<NotificationItemViewModel> Items { get; set; } = new();
    }
}
