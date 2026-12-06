using Application.Services.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Persistence.Contexts;

namespace Persistence.Repositories;

public class RefreshTokenRepository : GuidRepositoryBase<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(BaseDbContext context, TimeProvider timeProvider)
        : base(context, timeProvider) { }

    public Task DeleteExpiredRefreshTokensAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        DateTime now = UtcNow;
        return Context
            .RefreshTokens.Where(r => r.UserId == userId && r.ExpirationDate <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> TryRevokeAsync(
        Guid id,
        string revokedByIp,
        string reason,
        string? replacedByToken,
        CancellationToken cancellationToken = default
    )
    {
        DateTime now = UtcNow;
        int affected = await Context
            .RefreshTokens.Where(r => r.Id == id && r.RevokedDate == null)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(r => r.RevokedDate, now)
                        .SetProperty(r => r.RevokedByIp, revokedByIp)
                        .SetProperty(r => r.ReasonRevoked, reason)
                        .SetProperty(r => r.ReplacedByToken, replacedByToken)
                        .SetProperty(r => r.UpdatedDate, now),
                cancellationToken
            );
        return affected == 1;
    }

    public Task<string?> GetReplacedByTokenAsync(Guid id, CancellationToken cancellationToken = default) =>
        Context
            .RefreshTokens.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => r.ReplacedByToken)
            .FirstOrDefaultAsync(cancellationToken);
}
