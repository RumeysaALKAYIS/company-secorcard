using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;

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
}
