using Application.Features.Auth.Constants;
using Application.Services.Auth;
using Application.Services.Localization;
using Application.Services.Security;
using Domain.Entities;
using NArchitecture.Core.Application.Rules;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using NArchitecture.Core.Localization.Abstraction;

namespace Application.Features.Auth.Rules;

public class AuthBusinessRules : BaseBusinessRules
{
    private readonly ILocalizationService _localizationService;
    private readonly IPasswordService _passwordService;
    private readonly TimeProvider _timeProvider;

    public AuthBusinessRules(
        ILocalizationService localizationService,
        IPasswordService passwordService,
        TimeProvider timeProvider
    )
    {
        _localizationService = localizationService;
        _passwordService = passwordService;
        _timeProvider = timeProvider;
    }

    private Task<string> message(string key) => _localizationService.GetProductMessageAsync(key, AuthMessages.SectionName);

    public async Task LoginShouldNotBeLocked(LoginLockState lockState)
    {
        if (lockState.IsLocked)
            throw new LoginLockedException(await message(AuthMessages.LoginLocked), lockState.LockedUntil!.Value);
    }

    /// <summary>Unknown email and wrong password end in the same exception and message (AC-2).</summary>
    public async Task<AuthorizationException> InvalidCredentials() =>
        new AuthorizationException(await message(AuthMessages.InvalidCredentials));

    /// <summary>Returns the verification result; a wrong password is reported by the caller.</summary>
    public PasswordCheckResult CheckPassword(User? user, string password)
    {
        if (user is null)
        {
            _passwordService.VerifyAgainstDummy(password);
            return PasswordCheckResult.Failed;
        }
        return _passwordService.Verify(user, password);
    }

    public async Task<AuthorizationException> SessionExpired() =>
        new AuthorizationException(await message(AuthMessages.SessionExpired));

    public bool IsRefreshTokenActive(RefreshToken refreshToken) =>
        refreshToken.RevokedDate is null && refreshToken.ExpirationDate > _timeProvider.GetUtcNow().UtcDateTime;
}
