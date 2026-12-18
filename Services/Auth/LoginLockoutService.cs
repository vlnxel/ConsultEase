using Microsoft.Extensions.Caching.Memory;

namespace ConsultEase.Services.Auth
{
    public sealed class LoginLockoutService : ILoginLockoutService
    {
        private const int MaxFailedAttempts = 5;
        private static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly IMemoryCache _cache;

        public LoginLockoutService(IMemoryCache cache)
        {
            _cache = cache;
        }

        private sealed class AttemptState
        {
            public int FailedCount { get; set; }
            public DateTimeOffset? LockoutUntilUtc { get; set; }
        }

        public LockoutStatus CheckLockout(string scope, string identifier)
        {
            string key = BuildKey(scope, identifier);
            if (!_cache.TryGetValue(key, out AttemptState? state) || state is null)
            {
                return new LockoutStatus(false, TimeSpan.Zero);
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            if (state.LockoutUntilUtc is DateTimeOffset until && until > now)
            {
                return new LockoutStatus(true, until - now);
            }

            if (state.LockoutUntilUtc is not null && state.LockoutUntilUtc <= now)
            {
                _cache.Remove(key);
            }

            return new LockoutStatus(false, TimeSpan.Zero);
        }

        public LockoutStatus RecordFailure(string scope, string identifier)
        {
            string key = BuildKey(scope, identifier);
            DateTimeOffset now = DateTimeOffset.UtcNow;

            if (!_cache.TryGetValue(key, out AttemptState? state) || state is null)
            {
                state = new AttemptState();
            }

            if (state.LockoutUntilUtc is DateTimeOffset existingLock && existingLock > now)
            {
                return new LockoutStatus(true, existingLock - now);
            }

            state.FailedCount += 1;
            if (state.FailedCount >= MaxFailedAttempts)
            {
                DateTimeOffset until = now.Add(LockoutDuration);
                state.LockoutUntilUtc = until;
                _cache.Set(key, state, LockoutDuration);
                return new LockoutStatus(true, LockoutDuration);
            }

            _cache.Set(key, state, FailureWindow);
            return new LockoutStatus(false, TimeSpan.Zero);
        }

        public void ResetFailures(string scope, string identifier)
        {
            _cache.Remove(BuildKey(scope, identifier));
        }

        private static string BuildKey(string scope, string identifier) =>
            $"auth-lockout:{scope.Trim().ToLowerInvariant()}:{identifier.Trim().ToLowerInvariant()}";
    }
}
