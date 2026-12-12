using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using Integration.Tests.Targets;

namespace Integration.Tests.Scorecard;

/// <summary>The empty home: four hero values without data and the current period label.</summary>
[Trait("Category", "Integration")]
public class ScorecardSummaryTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ScorecardSummaryTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    [Fact]
    public async Task Summary_HasPeriodLabelAndFourEmptyHeroValues()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        string token = (await _client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage response = await _client.GetAsync("/api/scorecard/summary", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonObject summary = await response.ReadJsonAsync();
        Assert.Equal("2026 Q4", summary["periodLabel"]?.GetValue<string>());
        Assert.Equal("TRY", summary["currency"]?.GetValue<string>());
        Assert.Null(summary["quarterTarget"]?["target"]);
        Assert.Null(summary["quarterTarget"]?["actual"]);
        Assert.Null(summary["openPipeline"]);
        Assert.Null(summary["monthNet"]);
        Assert.Null(summary["overdueCollections"]);
        Assert.Empty(summary["monthlyTrend"]!.AsArray());
    }

    /// <summary>Every role reads the Karne summary (0001/AC-11; spec 0003 PB-2).</summary>
    [Theory]
    [InlineData(UserRole.Owner)]
    [InlineData(UserRole.Sales)]
    [InlineData(UserRole.Finance)]
    [InlineData(UserRole.Viewer)]
    public async Task EveryRole_ReadsTheSummary(UserRole role)
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync(role);
        string token = (await _client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage response = await _client.GetAsync("/api/scorecard/summary", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("2026 Q4", (await response.ReadJsonAsync())["periodLabel"]?.GetValue<string>());
    }

    /// <summary>Spec 0002 AC-8: the quarter card shows the current fiscal quarter's effective target.</summary>
    [Fact]
    public async Task QuarterCard_Manual_MonthSum_None()
    {
        string token = (await _client.LoginAsync(await _factory.CreateOrganizationWithUserAsync())).AccessToken!;
        JsonObject none = await summaryAsync(token);
        Assert.Null(none["quarterTarget"]?["target"]);
        Assert.Null(none["quarterTarget"]?["difference"]);

        await _client.SaveAsync(
            token,
            [("2026-10", 1_500_000m), ("2026-11", 1_500_000m), ("2026-12", 1_500_000m), ("2026-09", 9m)]
        );
        JsonObject monthSum = await summaryAsync(token);
        Assert.Equal(4_500_000m, monthSum["quarterTarget"]!.Decimal("target"));
        Assert.Null(monthSum["quarterTarget"]?["actual"]);
        Assert.Null(monthSum["quarterTarget"]?["difference"]);

        await _client.SaveAsync(token, quarters: [(4, 4_800_000m)]);
        JsonObject manual = await summaryAsync(token);
        Assert.Equal(4_800_000m, manual["quarterTarget"]!.Decimal("target"));
        Assert.Equal(4_500_000m, manual["quarterTarget"]!.Decimal("monthSum"));
        Assert.Equal(300_000m, manual["quarterTarget"]!.Decimal("difference"));
        Assert.Null(manual["quarterTarget"]?["actual"]);
    }

    private async Task<JsonObject> summaryAsync(string token)
    {
        HttpResponseMessage response = await _client.GetAsync("/api/scorecard/summary", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }
}
