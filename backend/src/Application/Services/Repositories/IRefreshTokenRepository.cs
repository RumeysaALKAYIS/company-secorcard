using Domain.Entities;
using NArchitecture.Core.Persistence.Repositories;

namespace Application.Services.Repositories;

public interface IRefreshTokenRepository : IAsyncRepository<RefreshToken, Guid>, IRepository<RefreshToken, Guid>
{
    /// <summary>
    /// Permanently deletes the user's tokens that are past their expiration (review 1 L-5: the
    /// repository's DeleteRangeAsync only soft-deletes). Revoked but unexpired tokens are kept so
    /// that the reuse of a rotated token can still be detected (AC-4).
    /// </summary>
    Task DeleteExpiredRefreshTokensAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes the token only if nobody revoked it yet — one conditional UPDATE
    /// (<c>WHERE Id = @id AND RevokedDate IS NULL</c>). False: another request revoked it first
    /// (review 1 M-1). Every revocation goes through here, never through <c>UpdateAsync</c>
    /// (review 2 N-1): only the revocation columns are written, and <c>ReplacedByToken</c> only when
    /// <paramref name="replacedByToken"/> is given (a rotation); null leaves it untouched.
    /// </summary>
    Task<bool> TryRevokeAsync(
        Guid id,
        string revokedByIp,
        string reason,
        string? replacedByToken,
        CancellationToken cancellationToken = default
    );

    /// <summary>The token's successor as stored now (not a tracked, possibly stale copy).</summary>
    Task<string?> GetReplacedByTokenAsync(Guid id, CancellationToken cancellationToken = default);
}
