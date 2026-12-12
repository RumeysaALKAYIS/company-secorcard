using Domain.Tenancy;
using NArchitecture.Core.Persistence.Repositories;

namespace Domain.Entities;

/// <summary>
/// An append-only history record of one target change (D9, D10; spec 0002 R6): never updated,
/// never deleted — no repository method, API path or database statement may do either.
/// The records of one save share <see cref="ChangeSetId"/> and <see cref="ChangedAt"/>.
/// </summary>
public class TargetChange : Entity<Guid>, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public int FiscalYear { get; set; }
    public TargetKind Kind { get; set; }
    public DateOnly? Month { get; set; }
    public int? Quarter { get; set; }
    public decimal? OldAmount { get; set; }
    public decimal? NewAmount { get; set; }
    public Guid ChangedByUserId { get; set; }

    /// <summary>The changer's name when the change was made, so the record never changes later.</summary>
    public string ChangedByName { get; set; } = string.Empty;

    public DateTimeOffset ChangedAt { get; set; }
    public Guid ChangeSetId { get; set; }
}
