using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Targets;

/// <summary>Spec 0002 AC-10 (D12): an organization's targets and history never reach another one.</summary>
[Trait("Category", "Integration")]
[Trait("Rule", "D12")]
public class TargetsIsolationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public TargetsIsolationTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
        factory.MoveClockTo(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task OtherOrganization_NeitherSeesNorChangesTargetsOrHistory()
    {
        TestOrganization a = await _factory.CreateOrganizationAsync();
        TestOrganization b = await _factory.CreateOrganizationAsync();
        string ownerA = (await _client.LoginAsync(await _factory.CreateUserAsync(a, UserRole.Owner))).AccessToken!;
        string ownerB = (await _client.LoginAsync(await _factory.CreateUserAsync(b, UserRole.Owner))).AccessToken!;
        await _client.SaveAsync(ownerA, [("2026-12", 1_500_000m)], [(4, 4_800_000m)]);

        foreach (UserRole role in Enum.GetValues<UserRole>())
        {
            string token =
                role == UserRole.Owner
                    ? ownerB
                    : (await _client.LoginAsync(await _factory.CreateUserAsync(b, role))).AccessToken!;
            JsonObject seenByB = await _client.GetYearAsync(token);
            Assert.All(seenByB["months"]!.AsArray(), m => Assert.Null(m!["amount"]?.GetValue<decimal>()));
            Assert.Null(seenByB.Quarter(4).Decimal("manual"));
            Assert.Empty(seenByB.History());
            Assert.Equal(0, seenByB["version"]!.GetValue<int>());
        }

        JsonObject savedByB = await _client.SaveAsync(ownerB, [("2026-12", 7m)], [(4, 8m)]);
        Assert.Equal(7m, savedByB.MonthAmount("2026-12"));

        JsonObject stillA = await _client.GetYearAsync(ownerA);
        Assert.Equal(1_500_000m, stillA.MonthAmount("2026-12"));
        Assert.Equal(4_800_000m, stillA.Quarter(4).Decimal("manual"));
        Assert.Equal(2, stillA.History().Count);
        Assert.Equal(1, stillA["version"]!.GetValue<int>());
    }
}
