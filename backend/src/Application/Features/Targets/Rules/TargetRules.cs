using System.Globalization;
using Application.Features.Targets.Queries.GetTargetYear;
using Application.Services.Repositories;
using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Features.Targets.Rules;

/// <summary>
/// The arithmetic of targets (D9; spec 0002 R2, R5, R6) — only the backend computes totals
/// (docs/conventions.md, Data rules). Pure functions: no repository, no clock.
/// </summary>
public static class TargetRules
{
    /// <summary>The sum of the targets that are set; null ("hedef yok") when none is.</summary>
    public static decimal? SumOfSet(IEnumerable<decimal?> amounts)
    {
        decimal[] set = amounts.Where(a => a.HasValue).Select(a => a!.Value).ToArray();
        return set.Length == 0 ? null : set.Sum();
    }

    /// <summary>
    /// A quarter's figures: the month sum, the effective target (the manual one when set, else the
    /// month sum) and the difference manual − month sum, only when both exist and differ (R5).
    /// </summary>
    public static QuarterFigures Quarter(IEnumerable<decimal?> monthAmounts, decimal? manual)
    {
        decimal? monthSum = SumOfSet(monthAmounts);
        decimal? difference = manual.HasValue && monthSum.HasValue && manual.Value != monthSum.Value ? manual - monthSum : null;
        return new QuarterFigures(monthSum, manual, manual ?? monthSum, difference);
    }

    /// <summary>
    /// The periods whose amount really changes against <paramref name="current"/>, each with its old
    /// value; a requested value equal to the current one produces no change (R6).
    /// </summary>
    public static IReadOnlyList<TargetPeriodChange> Changes(
        IReadOnlyList<Target> current,
        IEnumerable<(TargetKind Kind, DateOnly? Month, int? Quarter, decimal? Amount)> requested
    )
    {
        List<TargetPeriodChange> changes = [];
        foreach ((TargetKind kind, DateOnly? month, int? quarter, decimal? amount) in requested)
        {
            decimal? old = current.SingleOrDefault(t => t.Kind == kind && t.Month == month && t.Quarter == quarter)?.Amount;
            if (old != amount)
                changes.Add(new TargetPeriodChange(kind, month, quarter, old, amount));
        }
        return changes;
    }

    /// <summary>Previous, current and next fiscal year of the organization's "today" (R1).</summary>
    public static IReadOnlyList<int> SelectableYears(Organization organization, DateTimeOffset utcNow)
    {
        FiscalYear current = FiscalYear.For(organization.TodayAt(utcNow), organization.FiscalYearStartMonth);
        return [current.Previous.Year, current.Year, current.Next.Year];
    }

    /// <summary>"YYYY-MM" of a month's first day.</summary>
    public static string PeriodOf(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    /// <summary>The first day of a "YYYY-MM" period; null when it is not one.</summary>
    public static DateOnly? ParsePeriod(string? period) =>
        DateOnly.TryParseExact(
            period + "-01",
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly month
        )
            ? month
            : null;

    /// <summary>The whole screen of a fiscal year (R1, R2, R5, R6).</summary>
    public static TargetYearResponse Response(
        Organization organization,
        FiscalYear year,
        TargetYearSnapshot snapshot,
        IReadOnlyList<int> selectableYears
    )
    {
        decimal? amountOf(DateOnly month) =>
            snapshot.Targets.SingleOrDefault(t => t.Kind == TargetKind.Month && t.Month == month)?.Amount;
        decimal? manualOf(int quarter) =>
            snapshot.Targets.SingleOrDefault(t => t.Kind == TargetKind.Quarter && t.Quarter == quarter)?.Amount;

        TargetMonthItem[] months = year
            .Months.Select(m => new TargetMonthItem(PeriodOf(m), year.QuarterOf(m), amountOf(m)))
            .ToArray();
        TargetQuarterItem[] quarters = Enumerable
            .Range(1, 4)
            .Select(q =>
            {
                QuarterFigures figures = Quarter(year.MonthsOf(q).Select(amountOf), manualOf(q));
                return new TargetQuarterItem(
                    q,
                    new FiscalQuarter(year.Year, q).Label,
                    figures.MonthSum,
                    figures.Manual,
                    figures.Effective,
                    figures.Difference
                );
            })
            .ToArray();
        TargetChangeItem[] history = snapshot
            .History.Select(c => new TargetChangeItem(
                c.Kind == TargetKind.Month && c.Month.HasValue ? PeriodOf(c.Month.Value) : null,
                c.Kind == TargetKind.Quarter ? c.Quarter : null,
                c.OldAmount,
                c.NewAmount,
                c.ChangedByName,
                c.ChangedAt
            ))
            .ToArray();

        return new TargetYearResponse(
            FiscalYear: year.Year,
            FiscalYearStartMonth: year.StartMonth,
            Currency: organization.Currency,
            TimeZoneId: organization.TimeZoneId,
            Version: snapshot.Version,
            SelectableYears: selectableYears,
            Months: months,
            Quarters: quarters,
            YearTotal: SumOfSet(months.Select(m => m.Amount)),
            History: history
        );
    }
}

public sealed record QuarterFigures(decimal? MonthSum, decimal? Manual, decimal? Effective, decimal? Difference);
