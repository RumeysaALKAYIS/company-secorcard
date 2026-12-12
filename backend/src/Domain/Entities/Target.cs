using Domain.Tenancy;
using NArchitecture.Core.Persistence.Repositories;

namespace Domain.Entities;

public enum TargetKind
{
    /// <summary>A month's collected-revenue target (D9).</summary>
    Month = 1,

    /// <summary>A manual quarter target (D9); when set, it is the quarter's effective target.</summary>
    Quarter = 2,
}

/// <summary>
/// One period's target in a fiscal year: a month (<see cref="Month"/>, first day of the month) or a
/// manual quarter (<see cref="Quarter"/>, 1 … 4). <see cref="Amount"/> null means "hedef yok" — a
/// removed target keeps its row, so the history (<see cref="TargetChange"/>) stays the record.
/// </summary>
public class Target : Entity<Guid>, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public int FiscalYear { get; set; }
    public TargetKind Kind { get; set; }
    public DateOnly? Month { get; set; }
    public int? Quarter { get; set; }
    public decimal? Amount { get; set; }
}
