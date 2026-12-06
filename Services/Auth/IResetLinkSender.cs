namespace ConsultEase.Services.Auth
{
    public interface IResetLinkSender
    {
        Task<string?> SendResetLinkAsync(string recipientEmail, string resetUrl);
    }
}
