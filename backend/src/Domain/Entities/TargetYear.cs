using Domain.Tenancy;
using NArchitecture.Core.Persistence.Repositories;

namespace Domain.Entities;

/// <summary>
/// The concurrency token of an organization's fiscal year of targets (spec 0002 R7): every save
/// raises <see cref="Version"/> by one, only when it still holds the value the saver loaded.
/// </summary>
public class TargetYear : Entity<Guid>, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public int FiscalYear { get; set; }
    public int Version { get; set; }
}
