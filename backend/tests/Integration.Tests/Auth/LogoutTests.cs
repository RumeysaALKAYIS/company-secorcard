using System.Net;
using Integration.Tests.Infrastructure;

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
