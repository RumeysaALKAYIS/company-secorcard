namespace Application.Services.Repositories;

/// <summary>
/// Persistent store of login attempts, so the throttle survives restarts (R3). An attempt is stored
/// before its password is checked; a failed one stays as the failure, a refused one is removed.
/// </summary>
public interface ILoginAttemptRepository
{
    /// <summary>Stores the attempt immediately (visible to concurrent requests) and returns its id.</summary>
    Task<Guid> AddAttemptAsync(string normalizedEmail, DateTimeOffset attemptedAt, CancellationToken cancellationToken = default);

    /// <summary>Times of the attempts for the email strictly after <paramref name="since"/>, oldest first.</summary>
    Task<IReadOnlyList<DateTimeOffset>> GetAttemptsSinceAsync(
        string normalizedEmail,
        DateTimeOffset since,
        CancellationToken cancellationToken = default
    );

    Task DeleteAttemptAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Removes the attempts of every email at or before <paramref name="before"/> (outside any window).</summary>
    Task DeleteAttemptsUntilAsync(DateTimeOffset before, CancellationToken cancellationToken = default);

    Task DeleteAllAttemptsAsync(string normalizedEmail, CancellationToken cancellationToken = default);
}
