using Domain.Entities;
using NArchitecture.Core.Security.JWT;

namespace Application.Services.AuthService;

public interface IAuthService
{
    public Task<AccessToken> CreateAccessToken(User user);
    public Task<RefreshToken> CreateRefreshToken(User user, string ipAddress);
    public Task<RefreshToken?> GetRefreshTokenByToken(string refreshToken);
    public Task<RefreshToken> AddRefreshToken(RefreshToken refreshToken);

    /// <summary>Permanently deletes the user's expired refresh tokens.</summary>
    public Task DeleteExpiredRefreshTokens(Guid userId);

    /// <summary>
    /// Revokes every still-active token issued after <paramref name="refreshToken"/> in its rotation
    /// chain, following the successors as they are stored now.
    /// </summary>
    public Task RevokeDescendantRefreshTokens(RefreshToken refreshToken, string ipAddress, string reason);

    public Task RevokeRefreshToken(RefreshToken token, string ipAddress, string? reason = null, string? replacedByToken = null);

    /// <summary>
    /// Stores a successor for <paramref name="refreshToken"/> and revokes it atomically (review 1 M-1).
    /// Null when another request revoked it first: the token was already used, the successor is
    /// revoked and the caller treats the request as a reuse.
    /// </summary>
    public Task<RefreshToken?> RotateRefreshToken(User user, RefreshToken refreshToken, string ipAddress);
}
