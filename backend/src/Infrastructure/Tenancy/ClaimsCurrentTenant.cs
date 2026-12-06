using System.Security.Claims;
using Application.Services.Tenancy;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Tenancy;

/// <summary>Resolves the tenant from the authenticated user's <c>org</c> claim.</summary>
public sealed class ClaimsCurrentTenant : ICurrentTenant
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ClaimsCurrentTenant(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? OrganizationId => readGuid(TenantClaimTypes.Organization);

    public Guid? UserId => readGuid(ClaimTypes.NameIdentifier);

    private Guid? readGuid(string claimType)
    {
        ClaimsPrincipal? principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
            return null;
        string? value = principal.FindFirst(claimType)?.Value;
        return Guid.TryParse(value, out Guid id) ? id : null;
    }
}
