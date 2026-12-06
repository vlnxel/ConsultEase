namespace ConsultEase.Services.Auth
{
    public interface IStudentSectionLookupService
    {
        Task<List<string>> GetSectionNamesAsync();
        Task<int?> ResolveValidSectionIdAsync(string? sectionName);
    }
}
