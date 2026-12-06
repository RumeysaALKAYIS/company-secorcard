using Application.Services.AuthService;
using NArchitecture.Core.Application.Responses;
using NArchitecture.Core.Security.Enums;
using NArchitecture.Core.Security.JWT;

namespace Application.Features.Auth.Commands.Login;

public class LoggedResponse : IResponse
{
    public AccessToken? AccessToken { get; set; }

    /// <summary>Goes only into the httpOnly cookie, never into the response body.</summary>
    public IssuedRefreshToken? RefreshToken { get; set; }

    public AuthenticatorType? RequiredAuthenticatorType { get; set; }

    public LoggedHttpResponse ToHttpResponse() =>
        new()
        {
            AccessToken = AccessToken?.Token,
            ExpiresAt = AccessToken is null ? null : new DateTimeOffset(AccessToken.ExpirationDate, TimeSpan.Zero),
            RequiredAuthenticatorType = RequiredAuthenticatorType,
        };

    public class LoggedHttpResponse
    {
        public string? AccessToken { get; set; }
        public DateTimeOffset? ExpiresAt { get; set; }
        public AuthenticatorType? RequiredAuthenticatorType { get; set; }
    }
}
