using ConsultEase.Models.Enums;

namespace ConsultEase.Services.Scheduling
{
    // ONE place that decides which appointment statuses still "use up" a seat in a slot.
    // Both the professor page and the student pages use this, so their numbers always agree.
    // Declined / Completed / Cancelled appointments do NOT use a seat.
    public static class SeatRules
    {
        public static readonly AppointmentStatusType[] SeatTakingStatuses =
        {
            AppointmentStatusType.Pending,
            AppointmentStatusType.Approved,
            AppointmentStatusType.RescheduleRequested
        };
    }
}
