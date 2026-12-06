using Application.Features.Auth.Rules;
using Application.Services.Auth;
using Application.Services.AuthenticatorService;
using Application.Services.AuthService;
using Application.Services.Repositories;
using Application.Services.Security;
using Domain.Entities;
using NArchitecture.Core.Mediator;
using NArchitecture.Core.Security.Enums;
using NArchitecture.Core.Security.JWT;

namespace Application.Features.Auth.Commands.Login;

public class LoginCommand : IRequest<LoggedResponse>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? AuthenticatorCode { get; set; }

    /// <summary>Set by the server from the connection, never from the request body.</summary>
    public string IpAddress { get; set; } = string.Empty;

    public class LoginCommandHandler : IRequestHandler<LoginCommand, LoggedResponse>
    {
        private readonly AuthBusinessRules _authBusinessRules;
        private readonly IAuthenticatorService _authenticatorService;
        private readonly IAuthService _authService;
        private readonly IUserRepository _userRepository;
        private readonly IPasswordService _passwordService;
        private readonly LoginThrottle _loginThrottle;

        public LoginCommandHandler(
            IUserRepository userRepository,
            IAuthService authService,
            AuthBusinessRules authBusinessRules,
            IAuthenticatorService authenticatorService,
            IPasswordService passwordService,
            LoginThrottle loginThrottle
        )
        {
            _userRepository = userRepository;
            _authService = authService;
            _authBusinessRules = authBusinessRules;
            _authenticatorService = authenticatorService;
            _passwordService = passwordService;
            _loginThrottle = loginThrottle;
        }

        public async Task<LoggedResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            // R3: the attempt is recorded before the password is looked at; a locked email is refused
            // (also when the password is correct). Recording first bounds parallel attempts (review 1 H-1).
            LoginLockState lockState = await _loginThrottle.RegisterAttemptAsync(request.Email, cancellationToken);
            await _authBusinessRules.LoginShouldNotBeLocked(lockState);

            User? user = await _userRepository.GetForAuthenticationByEmailAsync(
                User.NormalizeEmail(request.Email),
                cancellationToken
            );
            PasswordCheckResult passwordCheck = _authBusinessRules.CheckPassword(user, request.Password);
            if (user is null || passwordCheck is PasswordCheckResult.Failed)
                throw await _authBusinessRules.InvalidCredentials(); // the recorded attempt stays as the failure

            await _loginThrottle.ResetAsync(request.Email, cancellationToken);

            if (passwordCheck is PasswordCheckResult.SuccessRehashNeeded)
            {
                user.HashedPassword = _passwordService.Hash(user, request.Password);
                await _userRepository.UpdateAsync(user, cancellationToken);
            }

            LoggedResponse loggedResponse = new();

            if (user.AuthenticatorType is not AuthenticatorType.None)
            {
                if (request.AuthenticatorCode is null)
                {
                    await _authenticatorService.SendAuthenticatorCode(user);
                    loggedResponse.RequiredAuthenticatorType = user.AuthenticatorType;
                    return loggedResponse;
                }

                await _authenticatorService.VerifyAuthenticatorCode(user, request.AuthenticatorCode);
            }

            AccessToken createdAccessToken = await _authService.CreateAccessToken(user);

            Domain.Entities.RefreshToken createdRefreshToken = await _authService.CreateRefreshToken(user, request.IpAddress);
            Domain.Entities.RefreshToken addedRefreshToken = await _authService.AddRefreshToken(createdRefreshToken);
            await _authService.DeleteExpiredRefreshTokens(user.Id);

            loggedResponse.AccessToken = createdAccessToken;
            loggedResponse.RefreshToken = addedRefreshToken;
            return loggedResponse;
        }
    }
}
