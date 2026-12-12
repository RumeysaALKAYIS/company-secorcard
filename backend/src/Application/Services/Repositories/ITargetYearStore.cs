using Domain.Entities;

namespace Application.Services.Repositories;

/// <summary>
/// The targets of one fiscal year of the current organization (spec 0002), read and saved as a
/// whole. The history is append-only (D9, D10): this store has no way to change or remove a
/// <see cref="TargetChange"/>, and must never get one.
/// </summary>
public interface ITargetYearStore
{
    /// <summary>The year's version (0 before its first save), targets and history, newest first.</summary>
    Task<TargetYearSnapshot> LoadAsync(int fiscalYear, CancellationToken cancellationToken);

    /// <summary>
    /// In one database transaction: raises the year's version from <see cref="TargetYearSave.ExpectedVersion"/>
    /// by one — only when it still holds that value, else nothing is written and a
    /// <c>ConflictException</c> is thrown — then writes each change's new amount and its history record.
    /// </summary>
    Task SaveAsync(TargetYearSave save, CancellationToken cancellationToken);
}

public sealed record TargetYearSnapshot(int Version, IReadOnlyList<Target> Targets, IReadOnlyList<TargetChange> History);

/// <summary>One period whose amount changes: <see cref="OldAmount"/> as loaded at <see cref="TargetYearSave.ExpectedVersion"/>.</summary>
public sealed record TargetPeriodChange(TargetKind Kind, DateOnly? Month, int? Quarter, decimal? OldAmount, decimal? NewAmount);

public sealed record TargetYearSave(
    Guid OrganizationId,
    int FiscalYear,
    int ExpectedVersion,
    IReadOnlyList<TargetPeriodChange> Changes,
    Guid ChangedByUserId,
    string ChangedByName,
    DateTimeOffset ChangedAt
);
