using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;
using Persistence.Seed;

namespace Integration.Tests.Seed;

/// <summary>R11 / AC-13: demo organizations exist in Development only, and seeding twice creates nothing new.</summary>
[Trait("Category", "Integration")]
public class DevelopmentSeederTests
{
    /// <summary>Test-only value supplied through configuration, exactly as user-secrets would.</summary>
    private const string SeedPassword = "Dev-Only-Test-Parola-1!";

    private static async Task<CustomApiFactory> createFactoryAsync(string environment) =>
        new(
            environment,
            connectionString: await TestDatabase.Current.CreateMigratedDatabaseAsync(),
            settings: new Dictionary<string, string?> { [DevelopmentSeeder.PasswordKey] = SeedPassword }
        );

    [Fact]
    public async Task Development_SeedsDemoOrganizationsAndUsers_AndAyseCanSignIn()
    {
        await using CustomApiFactory factory = await createFactoryAsync("Development");
        HttpClient client = factory.CreateApiClient(); // starts the host, which seeds

        using (IServiceScope scope = factory.Services.CreateScope())
        {
            BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
            List<string> organizations = await context
                .Organizations.Select(o => o.Name)
                .OrderBy(n => n)
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(["Demo Kurum A", "Demo Kurum B"], organizations);

            List<User> users = await context
                .Users.IgnoreQueryFilters()
                .Include(u => u.Organization)
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(3, users.Count);
            User ayse = Assert.Single(users, u => u.Email == "ayse@demokurum-a.test");
            Assert.Equal("Ayşe Yılmaz", ayse.FullName);
            Assert.Equal(UserRole.Owner, ayse.Role);
            Assert.Equal("Demo Kurum A", ayse.Organization.Name);
            Assert.Contains(users, u => u.Organization.Name == "Demo Kurum A" && u.Role == UserRole.Viewer);
            Assert.Contains(users, u => u.Organization.Name == "Demo Kurum B" && u.Role == UserRole.Owner);
            Assert.DoesNotContain(users, u => u.HashedPassword.Contains(SeedPassword, StringComparison.Ordinal));
        }

        LoginResult login = await client.LoginAsync("ayse@demokurum-a.test", SeedPassword);
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
        JsonObject me = await (await client.GetAsync("/api/me", login.AccessToken)).ReadJsonAsync();
        Assert.Equal("Ayşe Yılmaz", me["fullName"]?.GetValue<string>());
        Assert.Equal("Demo Kurum A", me["organizationName"]?.GetValue<string>());
        Assert.Equal("2026 Q4", me["periodLabel"]?.GetValue<string>());
    }

    /// <summary>
    /// VERIFY V-1: on a database that does not exist yet, startup creates it and applies the
    /// migrations before the seeder runs (backend/README.md "Çalıştırma").
    /// </summary>
    [Fact]
    public async Task Development_OnANotYetExistingDatabase_CreatesAndMigratesItThenSeeds()
    {
        await using CustomApiFactory factory = new(
            "Development",
            connectionString: TestDatabase.Current.ReserveDatabase(),
            settings: new Dictionary<string, string?> { [DevelopmentSeeder.PasswordKey] = SeedPassword }
        );
        HttpClient client = factory.CreateApiClient(); // starts the host: migrate, then seed

        using (IServiceScope scope = factory.Services.CreateScope())
        {
            BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
            Assert.Empty(await context.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
            Assert.Equal(3, await context.Users.IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken));
        }
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync("ayse@demokurum-a.test", SeedPassword)).Response.StatusCode);
    }

    [Fact]
    public async Task SeedingTwice_CreatesNoDuplicates()
    {
        await using CustomApiFactory factory = await createFactoryAsync("Development");
        _ = factory.CreateApiClient(); // first run at startup

        using (IServiceScope scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync(TestContext.Current.CancellationToken);

        using IServiceScope check = factory.Services.CreateScope();
        BaseDbContext context = check.ServiceProvider.GetRequiredService<BaseDbContext>();
        Assert.Equal(2, await context.Organizations.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(3, await context.Users.IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task OtherEnvironments_SeedNothing(string environment)
    {
        await using CustomApiFactory factory = await createFactoryAsync(environment);
        HttpClient client = factory.CreateApiClient();

        using (IServiceScope scope = factory.Services.CreateScope())
        {
            BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
            Assert.Equal(0, await context.Organizations.CountAsync(TestContext.Current.CancellationToken));
            Assert.Equal(0, await context.Users.IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken));
        }

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostLoginAsync("ayse@demokurum-a.test", SeedPassword)).StatusCode
        );
    }
}
