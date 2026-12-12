namespace ConsultEase.Models.Enums
{
    // Every stage an appointment can be in.
    public enum AppointmentStatusType
    {
        Pending,                   
        Approved,                  
        Declined,                  
        Completed,                 
        RescheduleRequested,       
        CancelledDueToEmergency,
        CancelledByStudent         // student cancelled their own request (added at the END so saved numbers don't change)
    }
}
