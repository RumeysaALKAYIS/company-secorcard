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

    public async Task<IReadOnlyList<DateTimeOffset>> GetFailuresSinceAsync(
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

    public async Task AddFailureAsync(
        string normalizedEmail,
        DateTimeOffset attemptedAt,
        CancellationToken cancellationToken = default
    )
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        _context.LoginAttempts.Add(
            new LoginAttempt
            {
                Id = Guid.CreateVersion7(now),
                NormalizedEmail = normalizedEmail,
                AttemptedAt = attemptedAt.ToUniversalTime(),
                CreatedDate = now.UtcDateTime,
            }
        );
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteFailuresUntilAsync(
        string normalizedEmail,
        DateTimeOffset before,
        CancellationToken cancellationToken = default
    ) =>
        _context
            .LoginAttempts.Where(a => a.NormalizedEmail == normalizedEmail && a.AttemptedAt <= before)
            .ExecuteDeleteAsync(cancellationToken);

    public Task DeleteAllFailuresAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        _context.LoginAttempts.Where(a => a.NormalizedEmail == normalizedEmail).ExecuteDeleteAsync(cancellationToken);
}
