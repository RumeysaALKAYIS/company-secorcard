using Application.Services.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Persistence.Contexts;

namespace Persistence.Repositories;

public sealed class LoginAttemptRepository : ILoginAttemptRepository
{
    private readonly BaseDbContext _context;
    private readonly TimeProvider _timeProvider;

    public LoginAttemptRepository(BaseDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> AddAttemptAsync(
        string normalizedEmail,
        DateTimeOffset attemptedAt,
        CancellationToken cancellationToken = default
    )
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        LoginAttempt attempt = new()
        {
            Id = Guid.CreateVersion7(now),
            NormalizedEmail = normalizedEmail,
            AttemptedAt = attemptedAt.ToUniversalTime(),
            CreatedDate = now.UtcDateTime,
        };
        _context.LoginAttempts.Add(attempt);
        await _context.SaveChangesAsync(cancellationToken);
        return attempt.Id;
    }

    public async Task<IReadOnlyList<DateTimeOffset>> GetAttemptsSinceAsync(
        string normalizedEmail,
        DateTimeOffset since,
        CancellationToken cancellationToken = default
    ) =>
        await _context
            .LoginAttempts.AsNoTracking()
            .Where(a => a.NormalizedEmail == normalizedEmail && a.AttemptedAt > since)
            .OrderBy(a => a.AttemptedAt)
            .Select(a => a.AttemptedAt)
            .ToListAsync(cancellationToken);

    public Task DeleteAttemptAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.LoginAttempts.Where(a => a.Id == id).ExecuteDeleteAsync(cancellationToken);

    public Task DeleteAttemptsUntilAsync(DateTimeOffset before, CancellationToken cancellationToken = default) =>
        _context.LoginAttempts.Where(a => a.AttemptedAt <= before).ExecuteDeleteAsync(cancellationToken);

    public Task DeleteAllAttemptsAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        _context.LoginAttempts.Where(a => a.NormalizedEmail == normalizedEmail).ExecuteDeleteAsync(cancellationToken);
}
