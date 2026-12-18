
using ConsultEase.Models.Enums;

namespace ConsultEase.Services.Scheduling
{
    // Centralized rules for determining which appointments consume a seat.
    public static class SeatRules
    {
        public static readonly AppointmentStatusType[] SeatTakingStatuses =
        {
            AppointmentStatusType.Pending,
            AppointmentStatusType.Approved,
            AppointmentStatusType.RescheduleRequested,
            AppointmentStatusType.Rescheduled
        };
    }
}
