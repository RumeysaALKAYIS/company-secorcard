using Application.Features.Auth.Commands.Login;
using Application.Features.Auth.Commands.Logout;
using Application.Features.Auth.Commands.RefreshToken;
using Application.Services.AuthService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Controllers.Requests;

namespace WebAPI.Controllers;

/// <summary>Anonymous by design: these endpoints create, renew and end a session.</summary>
[Route("api/auth")]
[ApiController]
[AllowAnonymous]
public class AuthController : BaseController
{
    /// <summary>The refresh token cookie: httpOnly, Secure, SameSite=Strict, sent only to /api/auth (AC-5).</summary>
    public const string RefreshTokenCookieName = "refreshToken";
    public const string RefreshTokenCookiePath = "/api/auth";

    [HttpPost("login")]
    [ProducesResponseType<LoggedResponse.LoggedHttpResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        LoginCommand loginCommand = new()
        {
            Email = request.Email,
            Password = request.Password,
            AuthenticatorCode = request.AuthenticatorCode,
            IpAddress = getIpAddress(),
        };
        LoggedResponse result = await Mediator.Send(loginCommand, cancellationToken);

        if (result.RefreshToken is not null)
            setRefreshTokenCookie(result.RefreshToken);

        return Ok(result.ToHttpResponse());
    }

    [HttpPost("refresh")]
    [ProducesResponseType<RefreshedTokensResponse.RefreshedHttpResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        RefreshTokenCommand refreshTokenCommand = new()
        {
            RefreshToken = Request.Cookies[RefreshTokenCookieName] ?? string.Empty,
            IpAddress = getIpAddress(),
        };
        RefreshedTokensResponse result = await Mediator.Send(refreshTokenCommand, cancellationToken);
        setRefreshTokenCookie(result.RefreshToken);
        return Ok(result.ToHttpResponse());
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        LogoutCommand logoutCommand = new()
        {
            RefreshToken = Request.Cookies[RefreshTokenCookieName] ?? string.Empty,
            IpAddress = getIpAddress(),
        };
        await Mediator.Send(logoutCommand, cancellationToken);
        Response.Cookies.Delete(RefreshTokenCookieName, refreshCookieOptions(expires: null));
        return NoContent();
    }

    private void setRefreshTokenCookie(IssuedRefreshToken refreshToken) =>
        Response.Cookies.Append(
            RefreshTokenCookieName,
            refreshToken.Token,
            refreshCookieOptions(new DateTimeOffset(refreshToken.ExpirationDate, TimeSpan.Zero))
        );

    private static CookieOptions refreshCookieOptions(DateTimeOffset? expires) =>
        new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = RefreshTokenCookiePath,
            Expires = expires,
            IsEssential = true,
        };
}
