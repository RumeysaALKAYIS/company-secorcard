using System.Net;
using System.Text.Json.Nodes;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Targets;

/// <summary>Calls of the targets endpoints for the spec 0002 tests.</summary>
public static class TargetsApi
{
    public static async Task<JsonObject> GetYearAsync(this HttpClient client, string token, int fiscalYear = 2026)
    {
        HttpResponseMessage response = await client.GetAsync($"/api/targets/{fiscalYear}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    public static Task<HttpResponseMessage> PutYearAsync(
        this HttpClient client,
        string token,
        int? version,
        (string Period, decimal? Amount)[]? months = null,
        (int Quarter, decimal? Amount)[]? quarters = null,
        int fiscalYear = 2026
    ) =>
        client.SendAsync(
            HttpMethod.Put,
            $"/api/targets/{fiscalYear}",
            token,
            new
            {
                version,
                months = (months ?? []).Select(m => new { period = m.Period, amount = m.Amount }).ToArray(),
                quarters = (quarters ?? []).Select(q => new { quarter = q.Quarter, amount = q.Amount }).ToArray(),
            }
        );

    /// <summary>Saves at the year's current version and expects 200.</summary>
    public static async Task<JsonObject> SaveAsync(
        this HttpClient client,
        string token,
        (string Period, decimal? Amount)[]? months = null,
        (int Quarter, decimal? Amount)[]? quarters = null,
        int fiscalYear = 2026
    )
    {
        int version = (await client.GetYearAsync(token, fiscalYear))["version"]!.GetValue<int>();
        HttpResponseMessage response = await client.PutYearAsync(token, version, months, quarters, fiscalYear);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    public static decimal? MonthAmount(this JsonObject year, string period) =>
        year["months"]!.AsArray().Single(m => m!["period"]!.GetValue<string>() == period)!["amount"]?.GetValue<decimal>();

    public static JsonObject Quarter(this JsonObject year, int quarter) =>
        year["quarters"]!.AsArray().Single(q => q!["quarter"]!.GetValue<int>() == quarter)!.AsObject();

    public static JsonArray History(this JsonObject year) => year["history"]!.AsArray();

    /// <summary>Moves the fake clock forward to <paramref name="at"/> (it never goes back; tests of a class share it).</summary>
    public static void MoveClockTo(this ApiFactory factory, DateTimeOffset at)
    {
        if (factory.Clock.GetUtcNow() < at)
            factory.Clock.SetUtcNow(at);
    }

    public static decimal? Decimal(this JsonNode? node, string name) => node?[name]?.GetValue<decimal>();
}
