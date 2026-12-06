using Application.Features.Auth.Rules;
using Application.Services.AuthService;
using NArchitecture.Core.Mediator;

namespace Application.Features.Auth.Commands.Logout;

/// <summary>
/// R5 / AC-5: revokes only the refresh token of this session (the one in the request's cookie);
/// the user's other sessions keep working. Idempotent: an unknown or inactive token is a no-op.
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
            if (refreshToken is null || !_authBusinessRules.IsRefreshTokenActive(refreshToken))
                return;

            await _authService.RevokeRefreshToken(refreshToken, request.IpAddress, reason: "Logged out");
        }
    }
}
