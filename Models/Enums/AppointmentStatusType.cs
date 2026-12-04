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
        CancelledDueToEmergency    
    }
}
