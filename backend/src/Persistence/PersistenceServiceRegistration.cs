using Application.Services.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NArchitecture.Core.Persistence.DependencyInjection;
using Persistence.Contexts;
using Persistence.Repositories;
using Persistence.Seed;

namespace Persistence;

public static class PersistenceServiceRegistration
{
    public const string ConnectionStringName = "BaseDb";

    public static IServiceCollection AddPersistenceServices(this IServiceCollection services)
    {
        // Resolved lazily so hosts and tests can supply the connection string through any configuration source.
        services.AddDbContext<BaseDbContext>(
            (serviceProvider, options) =>
                options.UseNpgsql(getConnectionString(serviceProvider.GetRequiredService<IConfiguration>()))
        );
        services.AddDbMigrationApplier(serviceProvider => serviceProvider.GetRequiredService<BaseDbContext>());

        services.AddScoped<IEmailAuthenticatorRepository, EmailAuthenticatorRepository>();
        services.AddScoped<IOtpAuthenticatorRepository, OtpAuthenticatorRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ILoginAttemptRepository, LoginAttemptRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        services.AddScoped<DevelopmentSeeder>();

        return services;
    }

    private static string getConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString(ConnectionStringName) is { Length: > 0 } configured
            ? configured
            : throw new InvalidOperationException(
                $"Connection string \"{ConnectionStringName}\" is not configured (see backend/README.md)."
            );
}
