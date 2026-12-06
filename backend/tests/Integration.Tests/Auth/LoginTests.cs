using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;

namespace Integration.Tests.Auth;

[Trait("Category", "Integration")]
public class LoginTests : IClassFixture<IsolatedApiFactory>
{
    private readonly IsolatedApiFactory _factory;
    private readonly HttpClient _client;

    public LoginTests(IsolatedApiFactory factory)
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

    /// <summary>
    /// R3 / AC-3 under concurrency (review 1 H-1): parallel wrong-password logins for one email are
    /// evaluated at most five times per window; every other attempt is refused as locked.
    /// </summary>
    [Fact]
    public async Task ParallelWrongPasswords_AreEvaluatedAtMostFiveTimes()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();

        HttpResponseMessage[] responses = await Task.WhenAll(
            Enumerable.Range(1, 10).Select(i => _client.PostLoginAsync(user.Email, $"Yanlis-Parola-{i}!"))
        );

        int unauthorized = responses.Count(r => r.StatusCode == HttpStatusCode.Unauthorized);
        int locked = responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests);
        // Each attempt is recorded before it is counted: when all ten are recorded before any count,
        // every one sees ten and none is evaluated (0 is a valid outcome); never more than five.
        Assert.InRange(unauthorized, 0, 5);
        Assert.Equal(10, unauthorized + locked);
        foreach (HttpResponseMessage response in responses.Where(r => r.StatusCode == HttpStatusCode.TooManyRequests))
        {
            JsonObject problem = await response.ReadJsonAsync();
            Assert.Equal("login_locked", problem["code"]?.GetValue<string>());
            Assert.NotNull(response.Headers.RetryAfter);
        }
    }

    /// <summary>Once five failures locked the email, parallel logins with the correct password are all refused until the window ends.</summary>
    [Fact]
    public async Task AfterLock_ParallelCorrectPasswords_AreAllRefused()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        DateTimeOffset firstFailure = _factory.Clock.GetUtcNow();
        for (int i = 1; i <= 5; i++)
            Assert.Equal(
                HttpStatusCode.Unauthorized,
                (await _client.PostLoginAsync(user.Email, $"Yanlis-Parola-{i}!")).StatusCode
            );

        HttpResponseMessage[] correct = await Task.WhenAll(
            Enumerable.Range(1, 5).Select(_ => _client.PostLoginAsync(user.Email, user.Password))
        );

        Assert.All(correct, r => Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode));
        Assert.All(correct, r => Assert.Null(r.ReadRefreshCookie()));

        _factory.Clock.SetUtcNow(firstFailure.AddMinutes(15));
        Assert.Equal(HttpStatusCode.OK, (await _client.PostLoginAsync(user.Email, user.Password)).StatusCode);
    }

    /// <summary>Review 1 L-5: recording an attempt also removes attempts of any email that are outside the window.</summary>
    [Fact]
    public async Task RecordingAnAttempt_RemovesExpiredAttemptsOfOtherEmails()
    {
        string stale = TestData.UniqueEmail("stale");
        await _client.PostLoginAsync(stale, "Yanlis-Parola!");
        Assert.Equal(1, await countAttemptsAsync(stale));

        _factory.Clock.Advance(TimeSpan.FromMinutes(16));
        await _client.PostLoginAsync(TestData.UniqueEmail("other"), "Yanlis-Parola!");

        Assert.Equal(0, await countAttemptsAsync(stale));
    }

    private async Task<int> countAttemptsAsync(string email)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        string normalized = User.NormalizeEmail(email);
        return await context.LoginAttempts.CountAsync(
            a => a.NormalizedEmail == normalized,
            TestContext.Current.CancellationToken
        );
    }

    private static JsonObject withoutCorrelationId(JsonObject problem)
    {
        JsonObject copy = problem.DeepClone().AsObject();
        Assert.NotNull(copy["correlationId"]);
        copy.Remove("correlationId");
        return copy;
    }
}
