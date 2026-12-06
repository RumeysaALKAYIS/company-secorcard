using Application.Services.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Persistence.Contexts;

namespace Persistence.Repositories;

public class RefreshTokenRepository : GuidRepositoryBase<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(BaseDbContext context, TimeProvider timeProvider)
        : base(context, timeProvider) { }

    public Task<List<RefreshToken>> GetExpiredRefreshTokensAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        DateTime now = UtcNow;
        return Query().Where(r => r.UserId == userId && r.ExpirationDate <= now).ToListAsync(cancellationToken);
    }
}
