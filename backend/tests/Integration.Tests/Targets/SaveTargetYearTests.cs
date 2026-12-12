using System.Net;
using System.Text.Json.Nodes;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Targets;

/// <summary>Spec 0002 AC-3, AC-4, AC-7 (API): save and totals, value rules, manual quarter target.</summary>
[Trait("Category", "Integration")]
public class SaveTargetYearTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public SaveTargetYearTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
        factory.MoveClockTo(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
    }

    private async Task<string> ownerTokenAsync() =>
        (await _client.LoginAsync(await _factory.CreateOrganizationWithUserAsync())).AccessToken!;

    [Fact]
    public async Task SaveThenReload_TotalsAndNoTarget()
    {
        string token = await ownerTokenAsync();

        JsonObject saved = await _client.SaveAsync(
            token,
            [("2026-10", 1_500_000m), ("2026-11", 1_500_000m), ("2026-12", 1_500_000m), ("2026-02", 250_000m)]
        );
        JsonObject reloaded = await _client.GetYearAsync(token);

        Assert.Equal(1, saved["version"]!.GetValue<int>());
        foreach (JsonObject year in new[] { saved, reloaded })
        {
            Assert.Equal(1_500_000m, year.MonthAmount("2026-11"));
            Assert.Equal(4_500_000m, year.Quarter(4).Decimal("monthSum"));
            Assert.Equal(4_500_000m, year.Quarter(4).Decimal("effective"));
            Assert.Equal(250_000m, year.Quarter(1).Decimal("monthSum"));
            Assert.Null(year.Quarter(2).Decimal("monthSum"));
            Assert.Null(year.Quarter(2).Decimal("effective"));
            Assert.Equal(4_750_000m, year.Decimal("yearTotal"));
        }
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1000000000000")]
    [InlineData("12.5")]
    public async Task InvalidValue_SavesNothing(string invalid)
    {
        string token = await ownerTokenAsync();
        decimal amount = decimal.Parse(invalid, System.Globalization.CultureInfo.InvariantCulture);

        HttpResponseMessage response = await _client.PutYearAsync(token, 0, [("2026-10", 1_500_000m), ("2026-11", amount)]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonObject problem = await response.ReadJsonAsync();
        Assert.Equal("validation_failed", problem["code"]?.GetValue<string>());
        Assert.NotNull(problem["errors"]!["Months[1].Amount"]);
        JsonObject year = await _client.GetYearAsync(token);
        Assert.Null(year.MonthAmount("2026-10"));
        Assert.Equal(0, year["version"]!.GetValue<int>());
        Assert.Empty(year.History());
    }

    [Fact]
    public async Task BoundsAccepted_EmptyRemoves_ZeroCounts()
    {
        string token = await ownerTokenAsync();
        await _client.SaveAsync(token, [("2026-01", 0m), ("2026-02", 999_999_999_999m), ("2026-03", 5m)]);

        JsonObject year = await _client.SaveAsync(token, [("2026-03", null)]);

        Assert.Equal(0m, year.MonthAmount("2026-01"));
        Assert.Equal(999_999_999_999m, year.MonthAmount("2026-02"));
        Assert.Null(year.MonthAmount("2026-03"));
        Assert.Equal(999_999_999_999m, year.Quarter(1).Decimal("monthSum"));
        Assert.Equal(999_999_999_999m, year.Decimal("yearTotal"));
    }

    [Fact]
    public async Task MonthOutsideTheYear_OrTwice_IsAFieldError()
    {
        string token = await ownerTokenAsync();

        HttpResponseMessage outside = await _client.PutYearAsync(token, 0, [("2027-01", 1m)]);
        HttpResponseMessage twice = await _client.PutYearAsync(token, 0, [("2026-01", 1m), ("2026-01", 2m)]);

        Assert.Equal(HttpStatusCode.BadRequest, outside.StatusCode);
        Assert.NotNull((await outside.ReadJsonAsync())["errors"]!["Months[0].Period"]);
        Assert.Equal(HttpStatusCode.BadRequest, twice.StatusCode);
        Assert.Empty((await _client.GetYearAsync(token)).History());
    }

    [Fact]
    public async Task ManualQuarter_EffectiveAndHistory()
    {
        string token = await ownerTokenAsync();
        await _client.SaveAsync(token, [("2026-10", 1_500_000m), ("2026-11", 1_500_000m), ("2026-12", 1_500_000m)]);

        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        JsonObject withManual = await _client.SaveAsync(token, quarters: [(4, 4_800_000m)]);
        JsonObject q4 = withManual.Quarter(4);
        Assert.Equal(4_800_000m, q4.Decimal("manual"));
        Assert.Equal(4_800_000m, q4.Decimal("effective"));
        Assert.Equal(300_000m, q4.Decimal("difference"));
        Assert.Equal(4_500_000m, withManual.Decimal("yearTotal"));
        JsonNode newest = withManual.History()[0]!;
        Assert.Equal(4, newest["quarter"]!.GetValue<int>());
        Assert.Null(newest["period"]);

        JsonObject equal = await _client.SaveAsync(token, quarters: [(4, 4_500_000m)]);
        Assert.Null(equal.Quarter(4).Decimal("difference"));

        JsonObject removed = await _client.SaveAsync(token, quarters: [(4, null)]);
        Assert.Null(removed.Quarter(4).Decimal("manual"));
        Assert.Equal(4_500_000m, removed.Quarter(4).Decimal("effective"));
    }

    [Fact]
    public async Task ManualQuarterWithoutMonths_HasNoDifference()
    {
        string token = await ownerTokenAsync();

        JsonObject year = await _client.SaveAsync(token, quarters: [(1, 2_000_000m)]);

        Assert.Equal(2_000_000m, year.Quarter(1).Decimal("effective"));
        Assert.Null(year.Quarter(1).Decimal("difference"));
        Assert.Null(year.Decimal("yearTotal"));
    }
}
