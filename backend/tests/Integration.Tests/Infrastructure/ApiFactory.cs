using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Integration.Tests.Infrastructure;

/// <summary>
/// The real WebAPI host against the run's PostgreSQL database, with a <see cref="FakeTimeProvider"/>
/// starting at the spec's reference date (6 December 2026, 12:00 Istanbul). Production environment
/// unless a test needs another.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset Start = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Test-only HS512 key (≥ 64 characters); never a real secret.</summary>
    public const string TestSigningKey = "integration-tests-only-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz";

    private readonly string _environment;
    private readonly IReadOnlyDictionary<string, string?> _settings;
    private readonly Action<IServiceCollection>? _configureServices;

    public ApiFactory()
        : this(environment: "Production") { }

    protected ApiFactory(
        string environment,
        string? connectionString = null,
        IReadOnlyDictionary<string, string?>? settings = null,
        Action<IServiceCollection>? configureServices = null
    )
    {
        _environment = environment;
        ConnectionString = connectionString ?? TestDatabase.Current.ConnectionString;
        _settings = settings ?? new Dictionary<string, string?>();
        _configureServices = configureServices;
    }

    public FakeTimeProvider Clock { get; } = new(Start);

    /// <summary>The database the host uses; set before the host starts (first client or Services access).</summary>
    protected string ConnectionString { get; set; }

    private Dictionary<string, string?> allSettings()
    {
        Dictionary<string, string?> settings = new()
        {
            ["ConnectionStrings:BaseDb"] = ConnectionString,
            ["TokenOptions:SecurityKey"] = TestSigningKey,
            ["TokenOptions:Issuer"] = "secorcard",
            ["TokenOptions:Audience"] = "secorcard",
            ["TokenOptions:AccessTokenExpiration"] = "15",
            ["TokenOptions:RefreshTokenTTL"] = "7",
            // Never the developer's local database or seed password from environment/user-secrets.
            ["SECORCARD_DEV_PG"] = string.Empty,
            ["DevelopmentSeed:Password"] = string.Empty,
        };
        foreach ((string key, string? value) in _settings)
            settings[key] = value;
        return settings;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        foreach ((string key, string? value) in allSettings())
            builder.UseSetting(key, value);

        // Added last so it also wins over user-secrets and environment variables.
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(allSettings()));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            _configureServices?.Invoke(services);
        });
    }

    /// <summary>A client that never stores cookies: tests send the refresh cookie explicitly, like a second device would not.</summary>
    public HttpClient CreateApiClient() =>
        CreateClient(
            new WebApplicationFactoryClientOptions { HandleCookies = false, BaseAddress = new Uri("https://localhost") }
        );
}

/// <summary>
/// An <see cref="ApiFactory"/> on its own freshly migrated database. For test classes whose rows other
/// classes could disturb: every factory has its own fake clock, and the login throttle removes the
/// attempts of every email that are outside the window by its own clock (review 1 L-5).
/// </summary>
public sealed class IsolatedApiFactory : ApiFactory, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => ConnectionString = await TestDatabase.Current.CreateMigratedDatabaseAsync();
}

/// <summary>An <see cref="ApiFactory"/> with another environment, database, settings or service replacements.</summary>
public sealed class CustomApiFactory(
    string environment,
    string? connectionString = null,
    IReadOnlyDictionary<string, string?>? settings = null,
    Action<IServiceCollection>? configureServices = null
) : ApiFactory(environment, connectionString, settings, configureServices);
