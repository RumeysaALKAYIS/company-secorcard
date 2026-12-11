using System.Net;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence;
using Persistence.Contexts;

namespace Integration.Tests.Startup;

/// <summary>
/// Review 2 N-4: the application migrates (and creates) its database at startup only when
/// <c>Database:ApplyMigrationsOnStartup</c> is true — Development sets it; everywhere else migrations
/// are a separate deployment step and the runtime database user needs no DDL rights
/// (docs/architecture.md). Development with the setting: DevelopmentSeederTests (VERIFY V-1).
/// </summary>
[Trait("Category", "Integration")]
public class MigrationsOnStartupTests
{
    [Fact]
    public async Task Production_ByDefault_DoesNotCreateOrMigrateTheDatabase()
    {
        string connectionString = TestDatabase.Current.ReserveDatabase();
        await using CustomApiFactory factory = new("Production", connectionString);

        HttpClient client = factory.CreateApiClient(); // starts the host
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me", accessToken: null)).StatusCode);

        Assert.False(await TestDatabase.Current.ExistsAsync(connectionString));
    }

    [Fact]
    public async Task WithTheSettingTrue_CreatesAndMigratesTheDatabaseAtStartup()
    {
        string connectionString = TestDatabase.Current.ReserveDatabase();
        await using CustomApiFactory factory = new(
            "Production",
            connectionString,
            settings: new Dictionary<string, string?> { [PersistenceServiceRegistration.ApplyMigrationsOnStartupKey] = "true" }
        );

        _ = factory.CreateApiClient(); // starts the host

        Assert.True(await TestDatabase.Current.ExistsAsync(connectionString));
        using IServiceScope scope = factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        Assert.Empty(await context.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
    }
}
