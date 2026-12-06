namespace Application.Services.Auth;

/// <summary>Login refused by <see cref="LoginThrottle"/>; mapped to HTTP 429 with a ProblemDetails body.</summary>
public sealed class LoginLockedException : Exception
{
    public LoginLockedException(string message, DateTimeOffset lockedUntil)
        : base(message)
    {
        LockedUntil = lockedUntil;
    }

    public DateTimeOffset LockedUntil { get; }
}
