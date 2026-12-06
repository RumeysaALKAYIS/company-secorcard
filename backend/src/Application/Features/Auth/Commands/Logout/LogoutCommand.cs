using Application.Features.Auth.Rules;
using Application.Services.AuthService;
using NArchitecture.Core.Mediator;

namespace Application.Features.Auth.Commands.Logout;

/// <summary>
/// R5 / AC-5: revokes only the refresh token chain of this session (the token in the request's
/// cookie and any token issued after it by rotation); the user's other sessions keep working.
/// Idempotent: an unknown token, or one already revoked with nothing after it, is a no-op.
/// </summary>
public class LogoutCommand : IRequest
{
    public string RefreshToken { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;

    public class LogoutCommandHandler : IRequestHandler<LogoutCommand>
    {
        private readonly IAuthService _authService;
        private readonly AuthBusinessRules _authBusinessRules;

        public LogoutCommandHandler(IAuthService authService, AuthBusinessRules authBusinessRules)
        {
            _authService = authService;
            _authBusinessRules = authBusinessRules;
        }

        public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
        {
            Domain.Entities.RefreshToken? refreshToken = await _authService.GetRefreshTokenByToken(request.RefreshToken);
            if (refreshToken is null)
                return;

            if (_authBusinessRules.IsRefreshTokenActive(refreshToken))
                await _authService.RevokeRefreshToken(refreshToken, request.IpAddress, reason: "Logged out");

            // Review 2 N-1: a cookie that was rotated meanwhile (another tab refreshed, or a refresh raced
            // this logout) still names this browser's session — its chain continues in the tokens issued
            // after it, which are revoked too. A no-op when the token has no successor.
            await _authService.RevokeDescendantRefreshTokens(refreshToken, request.IpAddress, reason: "Logged out");
        }
    }
}
