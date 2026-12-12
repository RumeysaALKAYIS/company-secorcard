using Application.Services.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;
using Persistence.Repositories;
using Persistence.Seed;

namespace Persistence;

public static class PersistenceServiceRegistration
{
    public const string ConnectionStringName = "BaseDb";

    /// <summary>
    /// Review 2 N-4: whether the host migrates (and creates) the database at startup. True only in
    /// Development (appsettings.Development.json); elsewhere migrations are a separate deployment step
    /// (docs/architecture.md) and the runtime database user needs no DDL rights.
    /// </summary>
    public const string ApplyMigrationsOnStartupKey = "Database:ApplyMigrationsOnStartup";

    public static IServiceCollection AddPersistenceServices(this IServiceCollection services)
    {
        // Resolved lazily so hosts and tests can supply the connection string through any configuration source.
        services.AddDbContext<BaseDbContext>(
            (serviceProvider, options) =>
                options.UseNpgsql(getConnectionString(serviceProvider.GetRequiredService<IConfiguration>()))
        );

        services.AddScoped<IEmailAuthenticatorRepository, EmailAuthenticatorRepository>();
        services.AddScoped<IOtpAuthenticatorRepository, OtpAuthenticatorRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ILoginAttemptRepository, LoginAttemptRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ITargetYearStore, TargetYearStore>();

        services.AddScoped<DevelopmentSeeder>();

        return services;
    }

    /// <summary>
    /// Creates the database when it does not exist and applies every pending migration; returns when
    /// done, so the host can seed and serve right after. Replaces nArchitecture's
    /// <c>UseDbMigrationApplier</c>, which returns without migrating when it cannot connect — exactly
    /// the case of a database that does not exist yet (VERIFY V-1). The host calls it only when
    /// <see cref="ApplyMigrationsOnStartupKey"/> is true (review 2 N-4).
    /// </summary>
    public static async Task ApplyMigrationsAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        await context.Database.MigrateAsync(cancellationToken);
    }

    private static string getConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString(ConnectionStringName) is { Length: > 0 } configured
            ? configured
            : throw new InvalidOperationException(
                $"Connection string \"{ConnectionStringName}\" is not configured (see backend/README.md)."
            );
}
