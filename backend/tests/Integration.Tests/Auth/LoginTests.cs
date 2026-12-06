using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Auth;

[Trait("Category", "Integration")]
public class LoginTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public LoginTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    /// <summary>AC-1: login returns an access token (body) and the refresh cookie; /api/me shows who and where.</summary>
    [Fact]
    public async Task ValidCredentials_ReturnsTokenAndMe()
    {
        TestOrganization organization = await _factory.CreateOrganizationAsync("Demo Test Kurumu");
        TestUser user = await _factory.CreateUserAsync(organization, UserRole.Owner, fullName: "Ayşe Yılmaz");

        LoginResult login = await _client.LoginAsync(user);

        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.NotNull(login.Cookie);
        JsonObject body = await login.Response.ReadJsonAsync();
        Assert.Null(body["refreshToken"]); // the refresh token is only in the httpOnly cookie

        HttpResponseMessage meResponse = await _client.GetAsync("/api/me", login.AccessToken);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        JsonObject me = await meResponse.ReadJsonAsync();
        Assert.Equal("Ayşe Yılmaz", me["fullName"]?.GetValue<string>());
        Assert.Equal("Sahip", me["roleLabel"]?.GetValue<string>());
        Assert.Equal("Demo Test Kurumu", me["organizationName"]?.GetValue<string>());
        Assert.Equal("2026 Q4", me["periodLabel"]?.GetValue<string>());
        Assert.Equal(user.Email, me["email"]?.GetValue<string>());
    }

    [Fact]
    public async Task EmailCaseAndWhitespace_DoNotMatter()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();

        LoginResult login = await _client.LoginAsync("  " + user.Email.ToUpperInvariant() + " ", user.Password);

        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
    }

    /// <summary>AC-2: unknown email and wrong password are indistinguishable (status and body).</summary>
    [Fact]
    public async Task UnknownEmail_And_WrongPassword_ReturnSameResponse()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();

        HttpResponseMessage wrongPassword = await _client.PostLoginAsync(user.Email, "Yanlis-Parola-1!");
        HttpResponseMessage unknownEmail = await _client.PostLoginAsync(TestData.UniqueEmail("unknown"), "Yanlis-Parola-1!");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(wrongPassword.StatusCode, unknownEmail.StatusCode);
        Assert.Equal(wrongPassword.Content.Headers.ContentType?.MediaType, unknownEmail.Content.Headers.ContentType?.MediaType);
        Assert.Null(wrongPassword.ReadRefreshCookie());
        Assert.Null(unknownEmail.ReadRefreshCookie());

        JsonObject first = withoutCorrelationId(await wrongPassword.ReadJsonAsync());
        JsonObject second = withoutCorrelationId(await unknownEmail.ReadJsonAsync());
        Assert.Equal(Api.Compact(first), Api.Compact(second));
        Assert.Equal("E-posta veya parola hatalı.", first["detail"]?.GetValue<string>());
    }

    /// <summary>AC-3: the 5th failure in 15 minutes locks the email — even the correct password — until 15 minutes after the first failure.</summary>
    [Fact]
    public async Task FifthFailure_LocksEvenCorrectPassword()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        DateTimeOffset firstFailure = _factory.Clock.GetUtcNow();

        for (int i = 1; i <= 5; i++)
        {
            HttpResponseMessage failure = await _client.PostLoginAsync(user.Email, $"Yanlis-Parola-{i}!");
            Assert.Equal(HttpStatusCode.Unauthorized, failure.StatusCode);
            _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        HttpResponseMessage locked = await _client.PostLoginAsync(user.Email, user.Password);
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.Null(locked.ReadRefreshCookie());
        JsonObject problem = await locked.ReadJsonAsync();
        Assert.Equal("login_locked", problem["code"]?.GetValue<string>());
        Assert.NotNull(locked.Headers.RetryAfter);

        _factory.Clock.SetUtcNow(firstFailure.AddMinutes(15).AddSeconds(-1));
        Assert.Equal(HttpStatusCode.TooManyRequests, (await _client.PostLoginAsync(user.Email, user.Password)).StatusCode);

        _factory.Clock.SetUtcNow(firstFailure.AddMinutes(15));
        Assert.Equal(HttpStatusCode.OK, (await _client.PostLoginAsync(user.Email, user.Password)).StatusCode);
    }

    [Fact]
    public async Task FourFailures_ThenCorrectPassword_Succeeds_AndResetsTheCounter()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();

        for (int i = 0; i < 4; i++)
            await _client.PostLoginAsync(user.Email, "Yanlis-Parola!");
        Assert.Equal(HttpStatusCode.OK, (await _client.PostLoginAsync(user.Email, user.Password)).StatusCode);

        // The counter restarted: four more failures still do not lock.
        for (int i = 0; i < 4; i++)
            await _client.PostLoginAsync(user.Email, "Yanlis-Parola!");
        Assert.Equal(HttpStatusCode.OK, (await _client.PostLoginAsync(user.Email, user.Password)).StatusCode);
    }

    /// <summary>The lock also applies to unregistered emails, so locking reveals nothing about which emails exist.</summary>
    [Fact]
    public async Task UnregisteredEmail_IsLockedLikeARegisteredOne()
    {
        string unknown = TestData.UniqueEmail("nobody");

        for (int i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostLoginAsync(unknown, "Yanlis-Parola!")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await _client.PostLoginAsync(unknown, "Yanlis-Parola!")).StatusCode);
    }

    [Fact]
    public async Task LockOfOneEmail_DoesNotAffectAnother()
    {
        TestUser locked = await _factory.CreateOrganizationWithUserAsync();
        TestUser other = await _factory.CreateOrganizationWithUserAsync();

        for (int i = 0; i < 5; i++)
            await _client.PostLoginAsync(locked.Email, "Yanlis-Parola!");

        Assert.Equal(HttpStatusCode.OK, (await _client.PostLoginAsync(other.Email, other.Password)).StatusCode);
    }

    private static JsonObject withoutCorrelationId(JsonObject problem)
    {
        JsonObject copy = problem.DeepClone().AsObject();
        Assert.NotNull(copy["correlationId"]);
        copy.Remove("correlationId");
        return copy;
    }
}
