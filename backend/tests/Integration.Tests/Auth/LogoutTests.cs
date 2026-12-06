using System.Net;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;

namespace Integration.Tests.Auth;

/// <summary>AC-6: logout ends only the current session; other devices continue.</summary>
[Trait("Category", "Integration")]
public class LogoutTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public LogoutTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    [Fact]
    public async Task Logout_RevokesCurrentSessionOnly()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult deviceA = await _client.LoginAsync(user);
        LoginResult deviceB = await _client.LoginAsync(user);

        HttpResponseMessage logout = await _client.LogoutAsync(deviceA.Cookie!.Value);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(deviceA.Cookie.Value)).Response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.RefreshAsync(deviceB.Cookie!.Value)).Response.StatusCode);
    }

    /// <summary>
    /// Review 2 N-1: a logout that arrives with a cookie another tab already rotated ends this browser's
    /// session too — the tokens issued after it are revoked, so the newest cookie no longer refreshes.
    /// </summary>
    [Fact]
    public async Task Logout_WithARotatedToken_RevokesItsDescendants()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult otherDevice = await _client.LoginAsync(user);
        string first = (await _client.LoginAsync(user)).Cookie!.Value;
        string second = (await _client.RefreshAsync(first)).Cookie!.Value;
        string newest = (await _client.RefreshAsync(second)).Cookie!.Value;

        Assert.Equal(HttpStatusCode.NoContent, (await _client.LogoutAsync(first)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(newest)).Response.StatusCode);
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
            // Only the other device's session is left.
            Assert.Single(
                await context
                    .RefreshTokens.IgnoreQueryFilters()
                    .Where(r => r.UserId == user.Id && r.RevokedDate == null)
                    .Select(r => r.Id)
                    .ToListAsync(TestContext.Current.CancellationToken)
            );
        }
        Assert.Equal(HttpStatusCode.OK, (await _client.RefreshAsync(otherDevice.Cookie!.Value)).Response.StatusCode);
    }

    [Fact]
    public async Task Logout_ClearsTheCookieOnTheAuthPath()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult login = await _client.LoginAsync(user);

        HttpResponseMessage logout = await _client.LogoutAsync(login.Cookie!.Value);

        RefreshCookie cleared = Assert.IsType<RefreshCookie>(logout.ReadRefreshCookie());
        Assert.Equal(string.Empty, cleared.Value);
        Assert.Equal("/api/auth", cleared.Attribute("path"));
        Assert.True(cleared.HasAttribute("httponly"));
        Assert.True(cleared.HasAttribute("secure"));
        DateTimeOffset expires = DateTimeOffset.Parse(
            cleared.Attribute("expires")!,
            System.Globalization.CultureInfo.InvariantCulture
        );
        Assert.True(expires < _factory.Clock.GetUtcNow());
    }

    [Fact]
    public async Task Logout_WithoutCookie_IsANoOp()
    {
        Assert.Equal(HttpStatusCode.NoContent, (await _client.LogoutAsync(refreshToken: null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.LogoutAsync("bilinmeyen-token")).StatusCode);
    }

    [Fact]
    public async Task Logout_Twice_IsANoOp()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult login = await _client.LoginAsync(user);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.LogoutAsync(login.Cookie!.Value)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.LogoutAsync(login.Cookie.Value)).StatusCode);
    }
}
