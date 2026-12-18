namespace ConsultEase.Models.ViewModels
{
    public class AdminSystemRatingsViewModel
    {
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }
        public List<SystemRatingItemViewModel> Ratings { get; set; } = new();
    }

    public class SystemRatingItemViewModel
    {
        public int RatingId { get; set; }
        public int AppointmentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string StudentNumber { get; set; } = string.Empty;
        public int RatingScore { get; set; }
        public string? Feedback { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
