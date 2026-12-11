using Domain.Entities;
using NArchitecture.Core.Security.JWT;

namespace Application.Services.AuthService;

public interface IAuthService
{
    public Task<AccessToken> CreateAccessToken(User user);

    /// <summary>Creates and stores (hashed) a new refresh token; returns the plain value for the cookie.</summary>
    public Task<IssuedRefreshToken> IssueRefreshToken(User user, string ipAddress);

    /// <summary>The stored token for a plain value from a cookie (looked up by its hash).</summary>
    public Task<RefreshToken?> GetRefreshTokenByToken(string refreshToken);

    /// <summary>Permanently deletes the user's expired refresh tokens.</summary>
    public Task DeleteExpiredRefreshTokens(Guid userId);

    /// <summary>
    /// Revokes every still-active token issued after <paramref name="refreshToken"/> in its rotation
    /// chain, following the successors as they are stored now.
    /// </summary>
    public Task RevokeDescendantRefreshTokens(RefreshToken refreshToken, string ipAddress, string reason);

    /// <summary>
    /// Revokes the token if it is not revoked yet, with one conditional update that never touches its
    /// successor (<c>ReplacedByToken</c>). False: it was already revoked (review 2 N-1).
    /// </summary>
    public Task<bool> RevokeRefreshToken(RefreshToken token, string ipAddress, string reason);

    /// <summary>
    /// Stores a successor for <paramref name="refreshToken"/> and revokes it atomically (review 1 M-1).
    /// Null when another request revoked it first: the token was already used, the successor is
    /// revoked and the caller treats the request as a reuse.
    /// </summary>
    public Task<IssuedRefreshToken?> RotateRefreshToken(User user, RefreshToken refreshToken, string ipAddress);
}
