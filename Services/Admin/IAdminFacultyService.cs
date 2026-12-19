using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Auth;

namespace ConsultEase.Services.Admin
{
    public interface IAdminFacultyService
    {
        Task<AuthOperationResult> ProvisionProfessorAsync(ProvisionProfessorInputModel input);
        Task<AuthOperationResult> VerifyProfessorAsync(int professorId);
        Task<AuthOperationResult> DeclineProfessorAsync(int professorId);
        Task<AuthOperationResult> SetProfessorActiveStatusAsync(int professorId, bool isActive);
        Task<AuthOperationResult> SetStudentActiveStatusAsync(int studentId, bool isActive);
        Task<AuthOperationResult> UpdateProfessorDetailsAsync(EditProfessorInputModel input);
        Task<AuthOperationResult> ResetProfessorPasswordAsync(ResetProfessorPasswordInputModel input);
    }
}
