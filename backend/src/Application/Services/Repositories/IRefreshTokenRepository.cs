using Domain.Entities;
using NArchitecture.Core.Persistence.Repositories;

namespace Application.Services.Repositories;

public interface IRefreshTokenRepository : IAsyncRepository<RefreshToken, Guid>, IRepository<RefreshToken, Guid>
{
    /// <summary>
    /// Tokens of the user that are past their expiration. Revoked but unexpired tokens are kept so
    /// that the reuse of a rotated token can still be detected (AC-4).
    /// </summary>
    Task<List<RefreshToken>> GetExpiredRefreshTokensAsync(Guid userId, CancellationToken cancellationToken = default);
}
