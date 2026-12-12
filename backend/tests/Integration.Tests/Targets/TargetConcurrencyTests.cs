using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Targets;

/// <summary>Spec 0002 AC-11 (R7): a save from a stale screen is rejected; nothing is silently overwritten.</summary>
[Trait("Category", "Integration")]
public class TargetConcurrencyTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public TargetConcurrencyTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
        factory.MoveClockTo(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
    }

    private async Task<(string First, string Second)> twoOwnerSessionsAsync()
    {
        TestOrganization organization = await _factory.CreateOrganizationAsync();
        TestUser owner = await _factory.CreateUserAsync(organization, UserRole.Owner);
        TestUser otherOwner = await _factory.CreateUserAsync(organization, UserRole.Owner);
        return ((await _client.LoginAsync(owner)).AccessToken!, (await _client.LoginAsync(otherOwner)).AccessToken!);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StaleVersion_Gets409_FirstKept(bool yearHadTargets)
    {
        (string first, string second) = await twoOwnerSessionsAsync();
        if (yearHadTargets)
            await _client.SaveAsync(first, [("2026-10", 1_000_000m)]);
        int loadedBySecond = (await _client.GetYearAsync(second))["version"]!.GetValue<int>();

        await _client.SaveAsync(first, [("2026-12", 1_500_000m)]);
        HttpResponseMessage stale = await _client.PutYearAsync(
            second,
            loadedBySecond,
            [("2026-12", 2_000_000m), ("2026-11", 9m)]
        );

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        JsonObject problem = await stale.ReadJsonAsync();
        Assert.Equal("conflict", problem["code"]?.GetValue<string>());
        Assert.StartsWith("Hedefler siz düzenlerken başka biri tarafından değiştirildi.", problem["detail"]?.GetValue<string>());
        JsonObject year = await _client.GetYearAsync(first);
        Assert.Equal(1_500_000m, year.MonthAmount("2026-12"));
        Assert.Null(year.MonthAmount("2026-11"));
        Assert.Equal(yearHadTargets ? 2 : 1, year.History().Count);
    }

    [Fact]
    public async Task ParallelSaves_AtMostOneWins()
    {
        (string first, string second) = await twoOwnerSessionsAsync();
        await _client.SaveAsync(first, [("2026-01", 1m)]);

        HttpResponseMessage[] responses = await Task.WhenAll(
            Enumerable
                .Range(0, 6)
                .Select(i => _client.PutYearAsync(i % 2 == 0 ? first : second, 1, [("2026-12", 1_000_000m + i)]))
        );

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.All(
            responses.Where(r => r.StatusCode != HttpStatusCode.OK),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode)
        );
        JsonObject year = await _client.GetYearAsync(first);
        Assert.Equal(2, year["version"]!.GetValue<int>());
        Assert.Equal(2, year.History().Count);
    }
}
