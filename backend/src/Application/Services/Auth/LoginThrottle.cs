using Application.Services.Repositories;
using Domain.Entities;

namespace Application.Services.Auth;

/// <summary>
/// R3 / AC-3: after <see cref="MaxFailures"/> failed logins for the same normalized email within
/// <see cref="Window"/>, logins with that email are refused — even with the correct password —
/// until <see cref="Window"/> has passed since the first of those failures. Applies identically
/// to unregistered emails; a successful login resets the counter. Time comes from
/// <see cref="TimeProvider"/>; attempts are stored in the database.
/// </summary>
public sealed class LoginThrottle
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly ILoginAttemptRepository _attempts;
    private readonly TimeProvider _timeProvider;

    public LoginThrottle(ILoginAttemptRepository attempts, TimeProvider timeProvider)
    {
        _attempts = attempts;
        _timeProvider = timeProvider;
    }

    public async Task<LoginLockState> GetStateAsync(string email, CancellationToken cancellationToken = default)
    {
        string normalizedEmail = User.NormalizeEmail(email);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        IReadOnlyList<DateTimeOffset> failures = await _attempts.GetFailuresSinceAsync(
            normalizedEmail,
            now - Window,
            cancellationToken
        );
        if (failures.Count < MaxFailures)
            return LoginLockState.Unlocked;

        DateTimeOffset firstFailure = failures.Min();
        return new LoginLockState(true, firstFailure + Window);
    }

    public async Task RecordFailureAsync(string email, CancellationToken cancellationToken = default)
    {
        string normalizedEmail = User.NormalizeEmail(email);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        await _attempts.DeleteFailuresUntilAsync(normalizedEmail, now - Window, cancellationToken);
        await _attempts.AddFailureAsync(normalizedEmail, now, cancellationToken);
    }

    public Task ResetAsync(string email, CancellationToken cancellationToken = default) =>
        _attempts.DeleteAllFailuresAsync(User.NormalizeEmail(email), cancellationToken);
}

public sealed record LoginLockState(bool IsLocked, DateTimeOffset? LockedUntil)
{
    public static LoginLockState Unlocked { get; } = new(false, null);
}
