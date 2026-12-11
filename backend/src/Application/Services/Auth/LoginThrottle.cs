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
/// <remarks>
/// Concurrency (review 1 H-1): every attempt is recorded <em>before</em> its password is checked and
/// then counted together with the attempts already in the window. The k-th recorded attempt therefore
/// sees at least k, so at most <see cref="MaxFailures"/> attempts per window are ever evaluated, however
/// many arrive in parallel. A refused attempt removes its own record (it was not evaluated and must not
/// extend the lock); an evaluated attempt that fails keeps its record as the failure; a success resets.
/// </remarks>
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

    /// <summary>
    /// Records a login attempt for <paramref name="email"/> and decides whether it may be evaluated.
    /// Locked: the attempt is refused and its record removed. Unlocked: the caller checks the password
    /// and, on success, calls <see cref="ResetAsync"/>; on failure the record stays.
    /// </summary>
    public async Task<LoginLockState> RegisterAttemptAsync(string email, CancellationToken cancellationToken = default)
    {
        string normalizedEmail = User.NormalizeEmail(email);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset windowStart = now - Window;

        // Review 1 L-5: attempts outside the window are useless for every email; keep the table small.
        await _attempts.DeleteAttemptsUntilAsync(windowStart, cancellationToken);
        Guid attemptId = await _attempts.AddAttemptAsync(normalizedEmail, now, cancellationToken);

        IReadOnlyList<DateTimeOffset> attempts = await _attempts.GetAttemptsSinceAsync(
            normalizedEmail,
            windowStart,
            cancellationToken
        );
        if (attempts.Count <= MaxFailures)
            return LoginLockState.Unlocked;

        await _attempts.DeleteAttemptAsync(attemptId, cancellationToken);
        return new LoginLockState(true, attempts.Min() + Window);
    }

    public Task ResetAsync(string email, CancellationToken cancellationToken = default) =>
        _attempts.DeleteAllAttemptsAsync(User.NormalizeEmail(email), cancellationToken);
}

public sealed record LoginLockState(bool IsLocked, DateTimeOffset? LockedUntil)
{
    public static LoginLockState Unlocked { get; } = new(false, null);
}
