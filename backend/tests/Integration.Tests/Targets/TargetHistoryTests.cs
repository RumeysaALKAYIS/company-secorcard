using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Persistence.Contexts;

namespace Integration.Tests.Targets;

/// <summary>Spec 0002 AC-5, AC-6 (D9, D10): one record per changed period, newest first, never changed.</summary>
[Trait("Category", "Integration")]
public class TargetHistoryTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public TargetHistoryTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
        factory.MoveClockTo(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task OneSave_OneRecordPerChangedPeriod_NewestFirst_AllRolesSee()
    {
        TestOrganization organization = await _factory.CreateOrganizationAsync();
        TestUser owner = await _factory.CreateUserAsync(organization, UserRole.Owner, fullName: "Ayşe Yılmaz");
        await _client.SaveAsync(
            (await _client.LoginAsync(owner)).AccessToken!,
            [("2026-10", 1_500_000m), ("2026-11", 1_500_000m)]
        );

        // A later save, in a fresh session: its records carry exactly that time (shown in the
        // organization's time zone by the screen, AC-5 "11.12.2026 15:04").
        _factory.Clock.Advance(TimeSpan.FromMinutes(5));
        DateTimeOffset at = _factory.Clock.GetUtcNow();
        string token = (await _client.LoginAsync(owner)).AccessToken!;
        await _client.SaveAsync(token, [("2026-10", 1_500_000m), ("2026-11", 1_200_000m), ("2026-12", 1_500_000m)]);

        foreach (UserRole role in Enum.GetValues<UserRole>())
        {
            TestUser reader = role == UserRole.Owner ? owner : await _factory.CreateUserAsync(organization, role);
            JsonArray history = (await _client.GetYearAsync((await _client.LoginAsync(reader)).AccessToken!)).History();

            Assert.Equal(4, history.Count);
            JsonNode[] newest = history.Take(2).Select(h => h!).ToArray();
            Assert.All(newest, h => Assert.Equal(at, h["changedAt"]!.GetValue<DateTimeOffset>()));
            Assert.All(newest, h => Assert.Equal("Ayşe Yılmaz", h["changedByName"]!.GetValue<string>()));
            JsonNode november = newest.Single(h => h["period"]!.GetValue<string>() == "2026-11");
            Assert.Equal(1_500_000m, november.Decimal("oldAmount"));
            Assert.Equal(1_200_000m, november.Decimal("newAmount"));
            JsonNode december = newest.Single(h => h["period"]!.GetValue<string>() == "2026-12");
            Assert.Null(december.Decimal("oldAmount"));
            Assert.Equal(1_500_000m, december.Decimal("newAmount"));
            Assert.DoesNotContain(newest, h => h["period"]!.GetValue<string>() == "2026-10");
        }
    }

    [Fact]
    public async Task ThreeChanges_ChainInOrder()
    {
        string token = (await _client.LoginAsync(await _factory.CreateOrganizationWithUserAsync())).AccessToken!;
        decimal?[] values = [1_000_000m, 1_100_000m, null];
        for (int i = 0; i < values.Length; i++)
        {
            _factory.Clock.Advance(TimeSpan.FromMinutes(1));
            await _client.SaveAsync(token, [("2026-12", values[i])]);
        }

        JsonNode[] history = (await _client.GetYearAsync(token)).History().Select(h => h!).ToArray();

        Assert.Equal(3, history.Length);
        Assert.Equal(
            new (decimal?, decimal?)[] { (1_100_000m, null), (1_000_000m, 1_100_000m), (null, 1_000_000m) },
            history.Select(h => (h.Decimal("oldAmount"), h.Decimal("newAmount")))
        );
    }

    [Fact]
    public async Task DirectUpdateOrDelete_IsRejectedByDatabase()
    {
        TestUser owner = await _factory.CreateOrganizationWithUserAsync();
        await _client.SaveAsync((await _client.LoginAsync(owner)).AccessToken!, [("2026-12", 1_500_000m)]);
        string connectionString = _factory.Services.GetRequiredService<IConfiguration>().GetConnectionString("BaseDb")!;

        await using NpgsqlConnection connection = new(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        foreach (
            string sql in new[]
            {
                $"UPDATE \"TargetChanges\" SET \"NewAmount\" = 1 WHERE \"OrganizationId\" = '{owner.OrganizationId}'",
                $"DELETE FROM \"TargetChanges\" WHERE \"OrganizationId\" = '{owner.OrganizationId}'",
                "TRUNCATE \"TargetChanges\"",
            }
        )
        {
            await using NpgsqlCommand command = new(sql, connection);
            PostgresException rejected = await Assert.ThrowsAsync<PostgresException>(() =>
                command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken)
            );
            Assert.Equal(PostgresErrorCodes.RestrictViolation, rejected.SqlState);
        }

        // The application refuses before the database is reached, too.
        (BaseDbContext context, _) = _factory.CreateTargetStore(owner.OrganizationId);
        await using (context)
        {
            TargetChange change = await context.TargetChanges.SingleAsync(TestContext.Current.CancellationToken);
            change.NewAmount = 1m;
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                context.SaveChangesAsync(TestContext.Current.CancellationToken)
            );
        }
        JsonNode record = Assert.Single((await _client.GetYearAsync((await _client.LoginAsync(owner)).AccessToken!)).History())!;
        Assert.Equal(1_500_000m, record.Decimal("newAmount"));
    }

    [Fact]
    public async Task NoApiPathChangesHistory()
    {
        RouteEndpoint[] targetEndpoints = _factory
            .Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("api/targets", StringComparison.OrdinalIgnoreCase) == true)
            .ToArray();
        string[] methods = targetEndpoints
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [])
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(["GET", "PUT"], methods);
        Assert.DoesNotContain(
            _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>(),
            e =>
                e.RoutePattern.RawText?.Contains("history", StringComparison.OrdinalIgnoreCase) == true
                || e.RoutePattern.RawText?.Contains("change", StringComparison.OrdinalIgnoreCase) == true
        );

        string token = (await _client.LoginAsync(await _factory.CreateOrganizationWithUserAsync())).AccessToken!;
        HttpResponseMessage delete = await _client.SendAsync(HttpMethod.Delete, "/api/targets/2026", token);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, delete.StatusCode);
    }
}
