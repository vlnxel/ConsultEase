namespace ConsultEase.Services.Auth
{
    public readonly record struct LockoutStatus(bool IsLockedOut, TimeSpan Remaining);

    public interface ILoginLockoutService
    {
        LockoutStatus CheckLockout(string scope, string identifier);
        LockoutStatus RecordFailure(string scope, string identifier);
        void ResetFailures(string scope, string identifier);
    }
}
