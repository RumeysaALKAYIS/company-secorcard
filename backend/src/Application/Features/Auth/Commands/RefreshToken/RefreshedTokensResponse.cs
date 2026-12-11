using Application.Services.AuthService;
using NArchitecture.Core.Application.Responses;
using NArchitecture.Core.Security.JWT;

namespace Application.Features.Auth.Commands.RefreshToken;

public class RefreshedTokensResponse : IResponse
{
    public AccessToken AccessToken { get; set; }

    /// <summary>Goes only into the httpOnly cookie, never into the response body.</summary>
    public IssuedRefreshToken RefreshToken { get; set; }

    public RefreshedTokensResponse(AccessToken accessToken, IssuedRefreshToken refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
    }

    public RefreshedHttpResponse ToHttpResponse() =>
        new(AccessToken.Token, new DateTimeOffset(AccessToken.ExpirationDate, TimeSpan.Zero));

    public sealed record RefreshedHttpResponse(string AccessToken, DateTimeOffset ExpiresAt);
}
