using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Targets;

/// <summary>Spec 0002 AC-9 (D13): only the Owner saves; other roles read and get 403 on save.</summary>
[Trait("Category", "Integration")]
[Trait("Rule", "D13")]
public class TargetsAuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public TargetsAuthTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
        factory.MoveClockTo(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData(UserRole.Sales)]
    [InlineData(UserRole.Finance)]
    [InlineData(UserRole.Viewer)]
    public async Task NonOwners_Get403_AndNothingChanges(UserRole role)
    {
        TestOrganization organization = await _factory.CreateOrganizationAsync();
        string ownerToken = (await _client.LoginAsync(await _factory.CreateUserAsync(organization, UserRole.Owner))).AccessToken!;
        string token = (await _client.LoginAsync(await _factory.CreateUserAsync(organization, role))).AccessToken!;
        await _client.SaveAsync(ownerToken, [("2026-12", 1_500_000m)]);

        JsonObject seen = await _client.GetYearAsync(token);
        HttpResponseMessage response = await _client.PutYearAsync(token, 1, [("2026-12", 1m), ("2026-11", 2m)], [(4, 3m)]);

        Assert.Equal(1_500_000m, seen.MonthAmount("2026-12"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("forbidden", (await response.ReadJsonAsync())["code"]?.GetValue<string>());
        JsonObject after = await _client.GetYearAsync(ownerToken);
        Assert.Equal(1_500_000m, after.MonthAmount("2026-12"));
        Assert.Null(after.MonthAmount("2026-11"));
        Assert.Null(after.Quarter(4).Decimal("manual"));
        Assert.Equal(1, after["version"]!.GetValue<int>());
        Assert.Single(after.History());
    }

    [Fact]
    public async Task Anonymous_Gets401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/targets/2026", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PutYearAsync(null!, 0, [("2026-12", 1m)])).StatusCode);
    }
}
