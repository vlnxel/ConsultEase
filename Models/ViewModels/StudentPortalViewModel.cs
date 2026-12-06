namespace ConsultEase.Models.ViewModels
{
    public class StudentPortalViewModel
    {
        public string ActiveTab { get; set; } = "login";
        public StudentLoginViewModel Login { get; set; } = new();
        public StudentRegisterViewModel Register { get; set; } = new();
        public List<string> AvailableSections { get; set; } = [];
    }
}
