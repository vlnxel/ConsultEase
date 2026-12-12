using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    public class SlotSelectionViewModel
    {
        public int ProfessorId { get; set; }
        public string ProfessorName { get; set; } = string.Empty;
        public string FacultyNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // Selected date filter (defaults to first available date if not provided)
        public DateTime? SelectedDate { get; set; }

        // Distinct dates that have open consultation slots for this professor
        public List<DateTime> AvailableDates { get; set; } = new();

        // Slots matching the selected date
        public List<ConsultationSlotOptionItem> Slots { get; set; } = new();
    }

    public class ConsultationSlotOptionItem
    {
        public int ConsultationId { get; set; }
        public DateTime ConsultationDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int MaxStudents { get; set; }
        public int BookedCount { get; set; }
        public ConsultationFormat ConsultationType { get; set; }
        public string? MeetingLink { get; set; }
        public string? RoomLocation { get; set; }
        public bool IsClosed { get; set; }
        public bool IsUnavailableByProfessor { get; set; }
        public bool IsPast { get; set; }           // the slot's start time already passed
        public bool IsBookedByMe { get; set; }     // this student already has a seat in this slot

        public int RemainingSlots => Math.Max(0, MaxStudents - BookedCount);

        public bool IsBookable =>
            !IsClosed &&
            !IsUnavailableByProfessor &&
            !IsPast &&
            !IsBookedByMe &&
            RemainingSlots > 0;
    }
}