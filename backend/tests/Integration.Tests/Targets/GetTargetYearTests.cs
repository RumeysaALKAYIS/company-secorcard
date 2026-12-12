using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Targets;

/// <summary>Spec 0002 AC-1, AC-2 (API): months in fiscal order; previous, current and next year only.</summary>
[Trait("Category", "Integration")]
public class GetTargetYearTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public GetTargetYearTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
        factory.MoveClockTo(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
    }

    private async Task<string> ownerTokenAsync(int fiscalYearStartMonth = 1)
    {
        TestOrganization organization = await _factory.CreateOrganizationAsync(fiscalYearStartMonth: fiscalYearStartMonth);
        TestUser owner = await _factory.CreateUserAsync(organization, UserRole.Owner);
        return (await _client.LoginAsync(owner)).AccessToken!;
    }

    [Fact]
    public async Task CurrentFiscalYear_ListsMonthsInFiscalOrder()
    {
        JsonObject january = await _client.GetYearAsync(await ownerTokenAsync(1));
        JsonObject april = await _client.GetYearAsync(await ownerTokenAsync(4));

        Assert.Equal(
            Enumerable.Range(1, 12).Select(m => $"2026-{m:00}"),
            january["months"]!.AsArray().Select(m => m!["period"]!.GetValue<string>())
        );
        Assert.Equal(2026, april["fiscalYear"]!.GetValue<int>());
        Assert.Equal("2026-04", april["months"]![0]!["period"]!.GetValue<string>());
        Assert.Equal("2027-03", april["months"]![11]!["period"]!.GetValue<string>());
        Assert.Equal(
            ["2026-04", "2026-05", "2026-06"],
            april["months"]!
                .AsArray()
                .Where(m => m!["quarter"]!.GetValue<int>() == 1)
                .Select(m => m!["period"]!.GetValue<string>())
        );
        Assert.Equal("TRY", january["currency"]!.GetValue<string>());
        Assert.Equal("Europe/Istanbul", january["timeZoneId"]!.GetValue<string>());
        Assert.Equal(0, january["version"]!.GetValue<int>());
        Assert.Empty(january.History());
    }

    [Fact]
    public async Task OnlyPreviousCurrentNextYears()
    {
        string token = await ownerTokenAsync();

        JsonObject current = await _client.GetYearAsync(token);
        Assert.Equal([2025, 2026, 2027], current["selectableYears"]!.AsArray().Select(y => y!.GetValue<int>()));
        Assert.Equal(2025, (await _client.GetYearAsync(token, 2025))["fiscalYear"]!.GetValue<int>());
        Assert.Equal(2027, (await _client.GetYearAsync(token, 2027))["fiscalYear"]!.GetValue<int>());

        foreach (int year in new[] { 2024, 2028 })
        {
            HttpResponseMessage response = await _client.GetAsync($"/api/targets/{year}", token);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("validation_failed", (await response.ReadJsonAsync())["code"]?.GetValue<string>());
        }
    }
}
