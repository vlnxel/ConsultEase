using ConsultEase.Models.Appointments;
using ConsultEase.Models.Enums;

namespace ConsultEase.Models.ViewModels
{
    public class ProfessorAppointmentsViewModel
    {
        public AppointmentStatusType? SelectedStatus { get; set; }
        public List<Appointment> Appointments { get; set; } = new();
        public List<ProfessorSlotRowViewModel> AvailableSlots { get; set; } = new();
        public Dictionary<int, PendingRescheduleInfo> PendingReschedules { get; set; } = new();
    }
}
