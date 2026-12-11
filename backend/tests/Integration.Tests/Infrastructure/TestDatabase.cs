using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Persistence.Contexts;

[assembly: AssemblyFixture(typeof(Integration.Tests.Infrastructure.TestDatabase))]

namespace Integration.Tests.Infrastructure;

/// <summary>
/// One real PostgreSQL database per test run: <c>secorcard_test_&lt;runId&gt;</c>, created and migrated at
/// start, dropped at the end. The server comes from <c>SECORCARD_TEST_PG</c> (a libpq URI; its database
/// part is the maintenance database). Leftovers of earlier, crashed runs older than an hour are dropped.
/// Tests never share rows: each test creates its own organizations and users.
/// </summary>
public sealed class TestDatabase : IAsyncLifetime
{
    public const string EnvironmentVariable = "SECORCARD_TEST_PG";
    private const string Prefix = "secorcard_test_";
    private const string RunIdFormat = "yyyyMMddHHmmss";
    private static readonly TimeSpan _leftoverAge = TimeSpan.FromHours(1);

    private static TestDatabase? _current;
    private readonly List<string> _databases = [];
    private string _maintenanceConnectionString = string.Empty;

    /// <summary>The run's shared, migrated database.</summary>
    public static TestDatabase Current =>
        _current ?? throw new InvalidOperationException("The TestDatabase assembly fixture has not been initialized.");

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        string uri =
            Environment.GetEnvironmentVariable(EnvironmentVariable)
            ?? throw new InvalidOperationException(
                $"{EnvironmentVariable} is not set: integration tests need a PostgreSQL server (libpq URI)."
            );
        _maintenanceConnectionString = ToNpgsqlConnectionString(uri);

        await dropLeftoversAsync();
        ConnectionString = await CreateMigratedDatabaseAsync();
        _current = this;
    }

    /// <summary>
    /// A connection string to a database of this run that does not exist yet (the host must create
    /// it); it is dropped at the end of the run like the others.
    /// </summary>
    public string ReserveDatabase()
    {
        string name =
            Prefix
            + TimeProvider.System.GetUtcNow().ToString(RunIdFormat, CultureInfo.InvariantCulture)
            + "_"
            + Guid.NewGuid().ToString("N")[..8];
        lock (_databases)
            _databases.Add(name);
        return new NpgsqlConnectionStringBuilder(_maintenanceConnectionString) { Database = name }.ConnectionString;
    }

    /// <summary>Whether the database a connection string names exists on the server.</summary>
    public async Task<bool> ExistsAsync(string connectionString)
    {
        string name = new NpgsqlConnectionStringBuilder(connectionString).Database!;
        await using NpgsqlConnection connection = new(_maintenanceConnectionString);
        await connection.OpenAsync();
        await using NpgsqlCommand command = new("SELECT EXISTS (SELECT 1 FROM pg_database WHERE datname = @name)", connection);
        command.Parameters.AddWithValue("name", name);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>A fresh, migrated database for tests that must see an empty schema (e.g. the seeder).</summary>
    public async Task<string> CreateMigratedDatabaseAsync()
    {
        string connectionString = ReserveDatabase();
        string name = new NpgsqlConnectionStringBuilder(connectionString).Database!;
        await executeAsync($"CREATE DATABASE \"{name}\"");

        await using BaseDbContext context = new(
            new DbContextOptionsBuilder<BaseDbContext>().UseNpgsql(connectionString).Options,
            NoTenant.Instance
        );
        await context.Database.MigrateAsync();
        return connectionString;
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        string[] databases;
        lock (_databases)
            databases = [.. _databases];
        foreach (string name in databases)
            await executeAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
    }

    private async Task dropLeftoversAsync()
    {
        List<string> names = [];
        await using (NpgsqlConnection connection = new(_maintenanceConnectionString))
        {
            await connection.OpenAsync();
            await using NpgsqlCommand command = new(
                "SELECT datname FROM pg_database WHERE datname LIKE 'secorcard\\_test\\_%'",
                connection
            );
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                names.Add(reader.GetString(0));
        }

        DateTimeOffset threshold = TimeProvider.System.GetUtcNow() - _leftoverAge;
        foreach (string name in names)
        {
            // Only databases of this naming scheme that are clearly from an earlier run (a parallel run is left alone).
            string stamp =
                name.Length >= Prefix.Length + RunIdFormat.Length
                    ? name.Substring(Prefix.Length, RunIdFormat.Length)
                    : string.Empty;
            if (
                DateTimeOffset.TryParseExact(
                    stamp,
                    RunIdFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out DateTimeOffset createdAt
                )
                && createdAt < threshold
            )
                await executeAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private async Task executeAsync(string sql)
    {
        await using NpgsqlConnection connection = new(_maintenanceConnectionString);
        await connection.OpenAsync();
        await using NpgsqlCommand command = new(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>postgresql://user:password@host:port/database?sslmode=… → Npgsql key=value connection string.</summary>
    public static string ToNpgsqlConnectionString(string uri)
    {
        if (
            !uri.StartsWith("postgres://", StringComparison.Ordinal) && !uri.StartsWith("postgresql://", StringComparison.Ordinal)
        )
            return uri; // already a key=value connection string

        Uri parsed = new(uri);
        NpgsqlConnectionStringBuilder builder = new()
        {
            Host = parsed.Host,
            Port = parsed.IsDefaultPort || parsed.Port <= 0 ? 5432 : parsed.Port,
            Database = Uri.UnescapeDataString(parsed.AbsolutePath.TrimStart('/')) is { Length: > 0 } database
                ? database
                : "postgres",
            Pooling = true,
        };
        if (parsed.UserInfo.Length > 0)
        {
            string[] parts = parsed.UserInfo.Split(':', 2);
            builder.Username = Uri.UnescapeDataString(parts[0]);
            if (parts.Length == 2)
                builder.Password = Uri.UnescapeDataString(parts[1]);
        }
        foreach (string pair in parsed.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] kv = pair.Split('=', 2);
            string key = Uri.UnescapeDataString(kv[0]);
            string value = kv.Length == 2 ? Uri.UnescapeDataString(kv[1]) : string.Empty;
            if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase))
                builder.SslMode = Enum.Parse<SslMode>(
                    value.Replace("-", string.Empty, StringComparison.Ordinal),
                    ignoreCase: true
                );
        }
        return builder.ConnectionString;
    }

    private sealed class NoTenant : Application.Services.Tenancy.ICurrentTenant
    {
        public static readonly NoTenant Instance = new();
        public Guid? OrganizationId => null;
        public Guid? UserId => null;
    }
}
