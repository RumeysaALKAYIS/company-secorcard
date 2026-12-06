namespace Domain.Tenancy;

/// <summary>
/// An entity that belongs to exactly one organization (tenant). Persistence applies a global
/// query filter to every implementation (D12); the value is only ever assigned by the server.
/// </summary>
public interface ITenantEntity
{
    Guid OrganizationId { get; set; }
}
