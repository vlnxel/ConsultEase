using ConsultEase.Models.ViewModels;

namespace ConsultEase.Services.Scheduling
{
    public interface IProfessorScheduleService
    {
        Task<ProfessorScheduleViewModel> GetScheduleAsync(int userId, string professorName);
        Task<SlotOperationResult> CreateSlotAsync(int userId, CreateSlotInputModel input);
        Task<SlotOperationResult> DeleteSlotAsync(int userId, int consultationId);
    }
}