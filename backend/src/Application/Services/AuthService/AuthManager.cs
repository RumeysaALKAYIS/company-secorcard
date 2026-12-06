using Application.Features.Auth.Mappers;
using Application.Services.Repositories;
using Application.Services.Security;
using Domain.Entities;
using NArchitecture.Core.Security.JWT;

namespace Application.Services.AuthService;

/// <remarks>
/// Refresh tokens are stored only as their SHA-256 hash (<see cref="RefreshTokenHash"/>), in both
/// <c>Token</c> and <c>ReplacedByToken</c>; the plain value exists only in the client's cookie.
/// </remarks>
public class AuthManager : IAuthService
{
    /// <summary>Upper bound when walking a rotation chain (a chain is one token per refresh).</summary>
    private const int MaxChainLength = 10_000;

    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenHelper<Guid, int, Guid> _tokenHelper;

    public AuthManager(IRefreshTokenRepository refreshTokenRepository, ITokenHelper<Guid, int, Guid> tokenHelper)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _tokenHelper = tokenHelper;
    }

    public Task<AccessToken> CreateAccessToken(User user)
    {
        AccessToken accessToken = _tokenHelper.CreateToken(user, RoleOperationClaims.For(user.Role));
        return Task.FromResult(accessToken);
    }

    public async Task<IssuedRefreshToken> IssueRefreshToken(User user, string ipAddress) =>
        (await issueAsync(user, ipAddress)).Issued;

    public Task DeleteExpiredRefreshTokens(Guid userId) => _refreshTokenRepository.DeleteExpiredRefreshTokensAsync(userId);

    public async Task<RefreshToken?> GetRefreshTokenByToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return null;
        string hash = RefreshTokenHash.Of(token);
        return await _refreshTokenRepository.GetAsync(predicate: r => r.Token == hash);
    }

    // Review 2 N-1: a conditional update of the revocation columns only. UpdateAsync (DbContext.Update)
    // would write every column with the values read earlier and wipe a concurrent rotation's ReplacedByToken.
    public Task<bool> RevokeRefreshToken(RefreshToken refreshToken, string ipAddress, string reason) =>
        _refreshTokenRepository.TryRevokeAsync(refreshToken.Id, ipAddress, reason, replacedByToken: null);

    public async Task<IssuedRefreshToken?> RotateRefreshToken(User user, RefreshToken refreshToken, string ipAddress)
    {
        // The successor is stored before the old token is revoked, so a concurrent request that loses
        // the race always finds it when it revokes the chain.
        (RefreshToken stored, IssuedRefreshToken issued) = await issueAsync(user, ipAddress);
        bool rotated = await _refreshTokenRepository.TryRevokeAsync(
            refreshToken.Id,
            ipAddress,
            reason: "Replaced by new token",
            replacedByToken: stored.Token
        );
        if (rotated)
            return issued;

        // Another request used the token first: the successor was never handed out.
        await RevokeRefreshToken(stored, ipAddress, reason: "Concurrent use of a refresh token");
        return null;
    }

    public async Task RevokeDescendantRefreshTokens(RefreshToken refreshToken, string ipAddress, string reason)
    {
        // Review 2 N-1: each link is revoked conditionally (a no-op when already revoked) and the next
        // link is read from the database after that, never from the copy read before. If a concurrent
        // request rotated the child in between, its successor is found and revoked in the next step; if
        // the revocation came first, that rotation fails and revokes its own successor.
        string? nextToken = await _refreshTokenRepository.GetReplacedByTokenAsync(refreshToken.Id);
        for (int step = 0; nextToken is not null && step < MaxChainLength; step++)
        {
            RefreshToken? child = await _refreshTokenRepository.GetAsync(
                predicate: r => r.Token == nextToken,
                enableTracking: false
            );
            if (child is null)
                return;
            await RevokeRefreshToken(child, ipAddress, reason);
            nextToken = await _refreshTokenRepository.GetReplacedByTokenAsync(child.Id);
        }
    }

    private async Task<(RefreshToken Stored, IssuedRefreshToken Issued)> issueAsync(User user, string ipAddress)
    {
        NArchitecture.Core.Security.Entities.RefreshToken<Guid, Guid> coreRefreshToken = _tokenHelper.CreateRefreshToken(
            user,
            ipAddress
        );
        RefreshToken refreshToken = RefreshTokenMapper.ToRefreshToken(coreRefreshToken);
        IssuedRefreshToken issued = new(refreshToken.Token, refreshToken.ExpirationDate);
        refreshToken.Token = RefreshTokenHash.Of(refreshToken.Token);
        RefreshToken stored = await _refreshTokenRepository.AddAsync(refreshToken);
        return (stored, issued);
    }
}
