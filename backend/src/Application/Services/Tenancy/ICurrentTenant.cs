using Application.Services.Auth;

namespace Application.Services.Tenancy;

/// <summary>
/// The organization and user of the current request, taken only from the authenticated user's
/// token (never from a request body). Null when the request is anonymous.
/// </summary>
public interface ICurrentTenant
{
    Guid? OrganizationId { get; }
    Guid? UserId { get; }
}

public static class TenantClaimTypes
{
    /// <summary>JWT claim carrying the user's organization id.</summary>
    public const string Organization = "org";
}

public static class CurrentTenantExtensions
{
    public static Guid RequireOrganizationId(this ICurrentTenant tenant) =>
        tenant.OrganizationId ?? throw new SessionInvalidException("Bu işlem için oturum açmalısınız.");

    public static Guid RequireUserId(this ICurrentTenant tenant) =>
        tenant.UserId ?? throw new SessionInvalidException("Bu işlem için oturum açmalısınız.");
}
