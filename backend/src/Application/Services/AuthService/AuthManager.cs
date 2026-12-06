using Application.Features.Auth.Mappers;
using Application.Services.Repositories;
using Application.Services.Security;
using Domain.Entities;
using NArchitecture.Core.Security.JWT;

namespace Application.Services.AuthService;

public class AuthManager : IAuthService
{
    /// <summary>Upper bound when walking a rotation chain (a chain is one token per refresh).</summary>
    private const int MaxChainLength = 10_000;

    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenHelper<Guid, int, Guid> _tokenHelper;
    private readonly TimeProvider _timeProvider;

    public AuthManager(
        IRefreshTokenRepository refreshTokenRepository,
        ITokenHelper<Guid, int, Guid> tokenHelper,
        TimeProvider timeProvider
    )
    {
        _refreshTokenRepository = refreshTokenRepository;
        _tokenHelper = tokenHelper;
        _timeProvider = timeProvider;
    }

    public Task<AccessToken> CreateAccessToken(User user)
    {
        AccessToken accessToken = _tokenHelper.CreateToken(user, RoleOperationClaims.For(user.Role));
        return Task.FromResult(accessToken);
    }

    public async Task<RefreshToken> AddRefreshToken(RefreshToken refreshToken)
    {
        RefreshToken addedRefreshToken = await _refreshTokenRepository.AddAsync(refreshToken);
        return addedRefreshToken;
    }

    public Task DeleteExpiredRefreshTokens(Guid userId) => _refreshTokenRepository.DeleteExpiredRefreshTokensAsync(userId);

    public async Task<RefreshToken?> GetRefreshTokenByToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return null;
        RefreshToken? refreshToken = await _refreshTokenRepository.GetAsync(predicate: r => r.Token == token);
        return refreshToken;
    }

    public async Task RevokeRefreshToken(
        RefreshToken refreshToken,
        string ipAddress,
        string? reason = null,
        string? replacedByToken = null
    )
    {
        refreshToken.RevokedDate = _timeProvider.GetUtcNow().UtcDateTime;
        refreshToken.RevokedByIp = ipAddress;
        refreshToken.ReasonRevoked = reason;
        refreshToken.ReplacedByToken = replacedByToken;
        await _refreshTokenRepository.UpdateAsync(refreshToken);
    }

    public async Task<RefreshToken?> RotateRefreshToken(User user, RefreshToken refreshToken, string ipAddress)
    {
        // The successor is stored before the old token is revoked, so a concurrent request that loses
        // the race always finds it when it revokes the chain.
        RefreshToken newRefreshToken = await AddRefreshToken(await CreateRefreshToken(user, ipAddress));
        bool rotated = await _refreshTokenRepository.TryRevokeAsync(
            refreshToken.Id,
            ipAddress,
            reason: "Replaced by new token",
            replacedByToken: newRefreshToken.Token
        );
        if (rotated)
            return newRefreshToken;

        // Another request used the token first: the successor was never handed out.
        await RevokeRefreshToken(newRefreshToken, ipAddress, reason: "Concurrent use of a refresh token");
        return null;
    }

    public async Task RevokeDescendantRefreshTokens(RefreshToken refreshToken, string ipAddress, string reason)
    {
        string? nextToken = await _refreshTokenRepository.GetReplacedByTokenAsync(refreshToken.Id);
        for (int step = 0; nextToken is not null && step < MaxChainLength; step++)
        {
            RefreshToken? child = await _refreshTokenRepository.GetAsync(predicate: r => r.Token == nextToken);
            if (child is null)
                return;
            if (child.RevokedDate is null)
                await RevokeRefreshToken(child, ipAddress, reason);
            nextToken = child.ReplacedByToken;
        }
    }

    public Task<RefreshToken> CreateRefreshToken(User user, string ipAddress)
    {
        NArchitecture.Core.Security.Entities.RefreshToken<Guid, Guid> coreRefreshToken = _tokenHelper.CreateRefreshToken(
            user,
            ipAddress
        );
        RefreshToken refreshToken = RefreshTokenMapper.ToRefreshToken(coreRefreshToken);
        return Task.FromResult(refreshToken);
    }
}
