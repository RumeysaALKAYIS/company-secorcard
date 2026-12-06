using Application.Services.Security;
using Application.Services.Tenancy;
using Infrastructure.Security;
using Infrastructure.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NArchitecture.Core.Security.JWT;

namespace Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICurrentTenant, ClaimsCurrentTenant>();
        services.AddSingleton<IPasswordService, PasswordService>();

        // Replaces nArchitecture's JwtHelper (registered by AddSecurityServices).
        services.Replace(ServiceDescriptor.Scoped<ITokenHelper<Guid, int, Guid>, JwtTokenHelper>());

        return services;
    }
}
