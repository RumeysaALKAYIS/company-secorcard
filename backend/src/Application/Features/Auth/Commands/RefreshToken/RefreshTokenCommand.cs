using Application.Features.Auth.Rules;
using Application.Services.AuthService;
using Application.Services.Repositories;
using Domain.Entities;
using NArchitecture.Core.Mediator;
using NArchitecture.Core.Security.JWT;

namespace Application.Features.Auth.Commands.RefreshToken;

/// <summary>
/// R4 / AC-4: rotates the refresh token on every use. A token that was already rotated and comes
/// back is a reuse: every token issued after it in the chain is revoked and the request refused.
/// Rotation is a conditional update, so of parallel requests with the same token at most one succeeds.
/// </summary>
public class RefreshTokenCommand : IRequest<RefreshedTokensResponse>
{
    public string RefreshToken { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;

    public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, RefreshedTokensResponse>
    {
        private readonly IAuthService _authService;
        private readonly IUserRepository _userRepository;
        private readonly AuthBusinessRules _authBusinessRules;

        public RefreshTokenCommandHandler(
            IAuthService authService,
            IUserRepository userRepository,
            AuthBusinessRules authBusinessRules
        )
        {
            _authService = authService;
            _userRepository = userRepository;
            _authBusinessRules = authBusinessRules;
        }

        public async Task<RefreshedTokensResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            Domain.Entities.RefreshToken? refreshToken = await _authService.GetRefreshTokenByToken(request.RefreshToken);
            if (refreshToken is null)
                throw await _authBusinessRules.SessionExpired();

            if (refreshToken.RevokedDate is not null && refreshToken.ReplacedByToken is not null)
            {
                // The revocations are saved before the refusal is thrown.
                await _authService.RevokeDescendantRefreshTokens(
                    refreshToken,
                    request.IpAddress,
                    reason: "Attempted reuse of a rotated refresh token"
                );
                throw await _authBusinessRules.SessionExpired();
            }

            if (!_authBusinessRules.IsRefreshTokenActive(refreshToken))
                throw await _authBusinessRules.SessionExpired();

            User? user = await _userRepository.GetForAuthenticationByIdAsync(refreshToken.UserId, cancellationToken);
            if (user is null)
                throw await _authBusinessRules.SessionExpired();

            // Atomic rotation (review 1 M-1): only one request can revoke the presented token. A request
            // that loses the race presented an already used token — a reuse, handled like the one above.
            Domain.Entities.RefreshToken? addedRefreshToken = await _authService.RotateRefreshToken(
                user,
                refreshToken,
                request.IpAddress
            );
            if (addedRefreshToken is null)
            {
                await _authService.RevokeDescendantRefreshTokens(
                    refreshToken,
                    request.IpAddress,
                    reason: "Attempted reuse of a rotated refresh token"
                );
                throw await _authBusinessRules.SessionExpired();
            }
            await _authService.DeleteExpiredRefreshTokens(user.Id);

            AccessToken createdAccessToken = await _authService.CreateAccessToken(user);

            return new RefreshedTokensResponse(createdAccessToken, addedRefreshToken);
        }
    }
}
