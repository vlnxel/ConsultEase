using System.ComponentModel.DataAnnotations;
using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    public class ProfessorScheduleViewModel
    {
        public string ProfessorName { get; set; } = "";
        public bool IsVerified { get; set; }

        public CreateSlotInputModel Input { get; set; } = new();
        public List<ProfessorSlotRowViewModel> UpcomingSlots { get; set; } = new();
        public List<ProfessorSlotRowViewModel> PastSlots { get; set; } = new();
    }

    // What the professor types in the "Create Slot" form
    public class CreateSlotInputModel
    {
        [Required(ErrorMessage = "Please pick a date.")]
        [DataType(DataType.Date)]
        public DateTime? ConsultationDate { get; set; }

        [Required(ErrorMessage = "Please pick a start time.")]
        public TimeSpan? StartTime { get; set; }

        [Required(ErrorMessage = "Please pick an end time.")]
        public TimeSpan? EndTime { get; set; }

        [Required(ErrorMessage = "Please enter the max number of students.")]
        [Range(1, 50, ErrorMessage = "Max students must be between 1 and 50.")]
        public int? MaxStudents { get; set; } = 5;

        public ConsultationFormat ConsultationType { get; set; } = ConsultationFormat.FaceToFace;

        [StringLength(100)]
        public string? RoomLocation { get; set; }     // Used when f2f

        [StringLength(500)]
        public string? MeetingLink { get; set; }      // Used when online
    }

    // One row in the slot list
    public class ProfessorSlotRowViewModel
    {
        public int ConsultationId { get; set; }
        public DateTime Date { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int MaxStudents { get; set; }
        public int BookedCount { get; set; }          // Pending + Approved + RescheduleRequested
        public ConsultationFormat Format { get; set; }
        public string? RoomLocation { get; set; }
        public string? MeetingLink { get; set; }
        public bool IsClosed { get; set; }

        public bool IsFull => BookedCount >= MaxStudents;
        public bool HasBookings => BookedCount > 0;
    }
}