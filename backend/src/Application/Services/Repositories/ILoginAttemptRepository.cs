namespace Application.Services.Repositories;

/// <summary>Persistent store of failed logins, so the throttle survives restarts (R3).</summary>
public interface ILoginAttemptRepository
{
    /// <summary>Times of the failures for the email strictly after <paramref name="since"/>, oldest first.</summary>
    Task<IReadOnlyList<DateTimeOffset>> GetFailuresSinceAsync(
        string normalizedEmail,
        DateTimeOffset since,
        CancellationToken cancellationToken = default
    );

    Task AddFailureAsync(string normalizedEmail, DateTimeOffset attemptedAt, CancellationToken cancellationToken = default);

    /// <summary>Removes failures at or before <paramref name="before"/> (outside any window).</summary>
    Task DeleteFailuresUntilAsync(string normalizedEmail, DateTimeOffset before, CancellationToken cancellationToken = default);

    Task DeleteAllFailuresAsync(string normalizedEmail, CancellationToken cancellationToken = default);
}
