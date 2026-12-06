using ConsultEase.Models.ViewModels;
using ConsultEase.Services.Auth;

namespace ConsultEase.Services.Admin
{
    public interface IAdminAcademicService
    {
        Task<AuthOperationResult> CreateCourseAsync(CreateCourseInputModel input);
        Task<AuthOperationResult> ToggleCourseActiveAsync(int courseId);
        Task<AuthOperationResult> CreateSectionAsync(CreateSectionInputModel input);
        Task<AuthOperationResult> AssignProfessorCourseAsync(AssignProfessorCourseInputModel input);
        Task<AuthOperationResult> RemoveAssignmentAsync(int professorCourseId);
    }
}
