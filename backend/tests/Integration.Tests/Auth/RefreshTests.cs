using System.Net;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;

namespace Integration.Tests.Auth;

/// <summary>AC-4 / AC-5: access token 15 minutes, refresh token 7 days in an httpOnly cookie, rotated on use, reuse detected.</summary>
[Trait("Category", "Integration")]
public class RefreshTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public RefreshTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    [Fact]
    public async Task RefreshCookie_IsHttpOnlySecureStrictAndScopedToAuth()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();

        LoginResult login = await _client.LoginAsync(user);

        RefreshCookie cookie = Assert.IsType<RefreshCookie>(login.Cookie);
        Assert.True(cookie.HasAttribute("httponly"), cookie.Raw);
        Assert.True(cookie.HasAttribute("secure"), cookie.Raw);
        Assert.Equal("strict", cookie.Attribute("samesite"), ignoreCase: true);
        Assert.Equal("/api/auth", cookie.Attribute("path"));
        Assert.Equal(
            _factory.Clock.GetUtcNow().AddDays(7),
            DateTimeOffset.Parse(cookie.Attribute("expires")!, System.Globalization.CultureInfo.InvariantCulture),
            TimeSpan.FromSeconds(1)
        );
    }

    [Fact]
    public async Task AccessToken_LivesFifteenMinutes()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        DateTimeOffset issuedAt = _factory.Clock.GetUtcNow();
        LoginResult login = await _client.LoginAsync(user);

        _factory.Clock.SetUtcNow(issuedAt.AddMinutes(15).AddSeconds(-1));
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/me", login.AccessToken)).StatusCode);

        _factory.Clock.SetUtcNow(issuedAt.AddMinutes(15).AddSeconds(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/me", login.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Refresh_RotatesTheCookie_AndIssuesAWorkingAccessToken()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult login = await _client.LoginAsync(user);
        _factory.Clock.Advance(TimeSpan.FromMinutes(20)); // the first access token has expired

        LoginResult refreshed = await _client.RefreshAsync(login.Cookie!.Value);

        Assert.Equal(HttpStatusCode.OK, refreshed.Response.StatusCode);
        Assert.NotNull(refreshed.Cookie);
        Assert.NotEqual(login.Cookie.Value, refreshed.Cookie.Value);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/me", refreshed.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_Returns401()
    {
        LoginResult refreshed = await _client.RefreshAsync(refreshToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, refreshed.Response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithUnknownToken_Returns401()
    {
        LoginResult refreshed = await _client.RefreshAsync("bu-bir-token-degil");

        Assert.Equal(HttpStatusCode.Unauthorized, refreshed.Response.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_ExpiresAfterSevenDays()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        DateTimeOffset issuedAt = _factory.Clock.GetUtcNow();
        LoginResult login = await _client.LoginAsync(user);

        _factory.Clock.SetUtcNow(issuedAt.AddDays(7).AddMinutes(1));

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(login.Cookie!.Value)).Response.StatusCode);
    }

    /// <summary>Reuse of a rotated token means it leaked: the whole chain after it is revoked.</summary>
    [Fact]
    public async Task ReusingARotatedToken_RevokesItsDescendants()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult login = await _client.LoginAsync(user);
        string first = login.Cookie!.Value;

        LoginResult second = await _client.RefreshAsync(first);
        Assert.Equal(HttpStatusCode.OK, second.Response.StatusCode);
        LoginResult third = await _client.RefreshAsync(second.Cookie!.Value);
        Assert.Equal(HttpStatusCode.OK, third.Response.StatusCode);

        // An attacker replays the first (already rotated) token.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(first)).Response.StatusCode);

        // The legitimate holder's newest token is now revoked too.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(third.Cookie!.Value)).Response.StatusCode);
    }

    /// <summary>
    /// Review 1 M-1: rotation is atomic — parallel refreshes with the same cookie yield at most one
    /// new session; the others are treated as reuse (401) and revoke the chain.
    /// </summary>
    [Fact]
    public async Task ParallelRefreshesWithTheSameCookie_AtMostOneSucceeds()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult login = await _client.LoginAsync(user);

        LoginResult[] results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _client.RefreshAsync(login.Cookie!.Value)));

        Assert.InRange(results.Count(r => r.Response.StatusCode == HttpStatusCode.OK), 0, 1);
        Assert.All(
            results.Where(r => r.Response.StatusCode != HttpStatusCode.OK),
            r => Assert.Equal(HttpStatusCode.Unauthorized, r.Response.StatusCode)
        );
        // A detected reuse revokes the chain: the winner's token no longer works either.
        foreach (LoginResult winner in results.Where(r => r.Response.StatusCode == HttpStatusCode.OK))
            Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(winner.Cookie!.Value)).Response.StatusCode);
    }

    /// <summary>
    /// Review 2 N-1: a reuse that walks the chain while the legitimate holder rotates a descendant at
    /// the same moment must not leave a live, detached successor — every revocation is conditional and
    /// never rewrites <c>ReplacedByToken</c>, and every link of the chain is read from the database.
    /// </summary>
    [Fact]
    public async Task ReuseRacingADescendantRefresh_LeavesNoUsableToken()
    {
        const int replaysPerIteration = 16;
        for (int iteration = 0; iteration < 50; iteration++)
        {
            TestUser user = await _factory.CreateOrganizationWithUserAsync();
            string first = (await _client.LoginAsync(user)).Cookie!.Value;
            LoginResult second = await _client.RefreshAsync(first);
            Assert.Equal(HttpStatusCode.OK, second.Response.StatusCode);
            string secondCookie = second.Cookie!.Value;

            // The refresh of the successor and replays of the rotated first token arrive together. The
            // replays start 0–4.9 ms later (five sweeps in 0.03125 ms steps; the refresh path is
            // longer), so that some chain walk reads the successor just before its rotation and writes
            // just after it.
            Task<LoginResult> descendantRefresh = _client.RefreshAsync(secondCookie);
            LoginResult[] replays = await Task.WhenAll(
                Enumerable
                    .Range(0, replaysPerIteration)
                    .Select(async k =>
                    {
                        await spinAsync(TimeSpan.FromMilliseconds(iteration % 10 * 0.5 + k * 0.03125));
                        return await _client.RefreshAsync(first);
                    })
            );
            LoginResult rotated = await descendantRefresh;

            Assert.All(replays, r => Assert.Equal(HttpStatusCode.Unauthorized, r.Response.StatusCode));
            int active = (await activeRefreshTokensAsync(user.Id)).Count;
            Assert.True(active == 0, $"Iteration {iteration}: {active} refresh token(s) of the chain still active.");
            List<string> cookies = [first, secondCookie];
            if (rotated.Response.StatusCode == HttpStatusCode.OK)
                cookies.Add(rotated.Cookie!.Value);
            foreach (string cookie in cookies)
                Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(cookie)).Response.StatusCode);
        }
    }

    /// <summary>Waits for sub-millisecond spans (Task.Delay is too coarse for this).</summary>
    private static Task spinAsync(TimeSpan duration) =>
        Task.Run(() =>
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            while (watch.Elapsed < duration)
                Thread.SpinWait(20);
        });

    private async Task<List<Domain.Entities.RefreshToken>> activeRefreshTokensAsync(Guid userId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        return await context
            .RefreshTokens.IgnoreQueryFilters()
            .Where(r => r.UserId == userId && r.RevokedDate == null)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Review 1 L-5: expired refresh tokens are removed from the database, not only soft-deleted.</summary>
    [Fact]
    public async Task ExpiredRefreshTokens_ArePermanentlyDeleted()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        await _client.LoginAsync(user);
        _factory.Clock.Advance(TimeSpan.FromDays(8));

        await _client.LoginAsync(user); // a login deletes the user's expired tokens

        using IServiceScope scope = _factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        int rows = await context
            .RefreshTokens.IgnoreQueryFilters()
            .CountAsync(r => r.UserId == user.Id, TestContext.Current.CancellationToken);
        Assert.Equal(1, rows);
    }

    /// <summary>
    /// Review 1 L-5: the database holds only a SHA-256 hash of each refresh token (also of the
    /// successor in the chain), so a database leak yields no usable session.
    /// </summary>
    [Fact]
    public async Task RefreshTokens_AreStoredOnlyAsSha256Hash()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        string first = (await _client.LoginAsync(user)).Cookie!.Value;
        string second = (await _client.RefreshAsync(first)).Cookie!.Value;

        using IServiceScope scope = _factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        List<Domain.Entities.RefreshToken> rows = await context
            .RefreshTokens.Where(r => r.UserId == user.Id)
            .OrderBy(r => r.CreatedDate)
            .ThenBy(r => r.Id)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, rows.Count);
        Assert.DoesNotContain(rows, r => r.Token == first || r.Token == second);
        Assert.DoesNotContain(rows, r => r.ReplacedByToken == second);
        Assert.Contains(rows, r => r.Token == sha256Hex(first) && r.ReplacedByToken == sha256Hex(second));
        Assert.Contains(rows, r => r.Token == sha256Hex(second) && r.RevokedDate is null);
    }

    private static string sha256Hex(string value) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)));

    [Fact]
    public async Task ReuseRevocation_DoesNotAffectOtherSessions()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        LoginResult deviceA = await _client.LoginAsync(user);
        LoginResult deviceB = await _client.LoginAsync(user);

        LoginResult rotated = await _client.RefreshAsync(deviceA.Cookie!.Value);
        Assert.Equal(HttpStatusCode.OK, rotated.Response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.RefreshAsync(deviceA.Cookie.Value)).Response.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await _client.RefreshAsync(deviceB.Cookie!.Value)).Response.StatusCode);
    }
}
