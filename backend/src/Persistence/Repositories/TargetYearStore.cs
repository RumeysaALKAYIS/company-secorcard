using Application.Features.Targets.Constants;
using Application.Services.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using Npgsql;
using Persistence.Contexts;

namespace Persistence.Repositories;

/// <summary>
/// <see cref="ITargetYearStore"/> on EF Core. The tenant filter applies to every query and to the
/// conditional version update (D12). The version is raised with a conditional
/// <c>ExecuteUpdateAsync</c>, never <c>UpdateAsync</c>, which would overwrite a concurrent save
/// (docs/conventions.md, Known traps); its row lock serializes concurrent saves until commit.
/// </summary>
public class TargetYearStore : ITargetYearStore
{
    private readonly BaseDbContext _context;
    private readonly TimeProvider _timeProvider;

    public TargetYearStore(BaseDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<TargetYearSnapshot> LoadAsync(int fiscalYear, CancellationToken cancellationToken)
    {
        int version = await _context
            .TargetYears.AsNoTracking()
            .Where(y => y.FiscalYear == fiscalYear)
            .Select(y => y.Version)
            .FirstOrDefaultAsync(cancellationToken);
        List<Target> targets = await _context
            .Targets.AsNoTracking()
            .Where(t => t.FiscalYear == fiscalYear)
            .ToListAsync(cancellationToken);
        List<TargetChange> history = await _context
            .TargetChanges.AsNoTracking()
            .Where(c => c.FiscalYear == fiscalYear)
            .OrderByDescending(c => c.ChangedAt)
            .ThenBy(c => c.Kind)
            .ThenBy(c => c.Month)
            .ThenBy(c => c.Quarter)
            .ToListAsync(cancellationToken);
        return new TargetYearSnapshot(version, targets, history);
    }

    public async Task SaveAsync(TargetYearSave save, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        await raiseVersionAsync(save, now, cancellationToken);

        List<Target> current = await _context.Targets.Where(t => t.FiscalYear == save.FiscalYear).ToListAsync(cancellationToken);
        Guid changeSetId = Guid.CreateVersion7(now);
        foreach (TargetPeriodChange change in save.Changes)
        {
            Target? target = current.SingleOrDefault(t =>
                t.Kind == change.Kind && t.Month == change.Month && t.Quarter == change.Quarter
            );
            if (target is null)
            {
                target = new Target
                {
                    Id = Guid.CreateVersion7(now),
                    OrganizationId = save.OrganizationId,
                    FiscalYear = save.FiscalYear,
                    Kind = change.Kind,
                    Month = change.Month,
                    Quarter = change.Quarter,
                    CreatedDate = now.UtcDateTime,
                };
                _context.Targets.Add(target);
            }
            else
            {
                target.UpdatedDate = now.UtcDateTime;
            }
            target.Amount = change.NewAmount;

            _context.TargetChanges.Add(
                new TargetChange
                {
                    Id = Guid.CreateVersion7(now),
                    OrganizationId = save.OrganizationId,
                    FiscalYear = save.FiscalYear,
                    Kind = change.Kind,
                    Month = change.Month,
                    Quarter = change.Quarter,
                    OldAmount = change.OldAmount,
                    NewAmount = change.NewAmount,
                    ChangedByUserId = save.ChangedByUserId,
                    ChangedByName = save.ChangedByName,
                    ChangedAt = save.ChangedAt,
                    ChangeSetId = changeSetId,
                    CreatedDate = now.UtcDateTime,
                }
            );
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task raiseVersionAsync(TargetYearSave save, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (save.ExpectedVersion == 0)
        {
            // The year's first save inserts its version row; a racing first save hits the unique index.
            _context.TargetYears.Add(
                new TargetYear
                {
                    Id = Guid.CreateVersion7(now),
                    OrganizationId = save.OrganizationId,
                    FiscalYear = save.FiscalYear,
                    Version = 1,
                    CreatedDate = now.UtcDateTime,
                }
            );
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException e)
                when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new ConflictException(TargetsMessages.ChangedByAnotherUser);
            }
            return;
        }

        int raised = await _context
            .TargetYears.Where(y => y.FiscalYear == save.FiscalYear && y.Version == save.ExpectedVersion)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(y => y.Version, save.ExpectedVersion + 1)
                        .SetProperty(y => y.UpdatedDate, now.UtcDateTime),
                cancellationToken
            );
        if (raised == 0)
            throw new ConflictException(TargetsMessages.ChangedByAnotherUser);
    }
}
