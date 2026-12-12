using Application.Features.Targets.Queries.GetTargetYear;
using Application.Features.Targets.Rules;
using Application.Services.Repositories;
using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Tests.Targets;

/// <summary>Spec 0002 R2, R5, R6 / AC-3, AC-4, AC-7: totals, effective target, difference, changes.</summary>
public class TargetRulesTests
{
    private static Target month(int year, int m, decimal? amount) =>
        new()
        {
            Kind = TargetKind.Month,
            FiscalYear = year,
            Month = new DateOnly(year, m, 1),
            Amount = amount,
        };

    private static Target quarter(int q, decimal? amount) =>
        new()
        {
            Kind = TargetKind.Quarter,
            FiscalYear = 2026,
            Quarter = q,
            Amount = amount,
        };

    [Fact]
    public void SumOfSet_CountsOnlySetTargets_ZeroIncluded_NullWhenNoneSet()
    {
        Assert.Equal(1_500_000m, TargetRules.SumOfSet([1_500_000m, null, 0m]));
        Assert.Equal(0m, TargetRules.SumOfSet([0m, null]));
        Assert.Null(TargetRules.SumOfSet([null, null, null]));
    }

    [Fact]
    public void Quarter_ManualAbove_MonthSum_DifferenceIsPositive_EffectiveIsManual()
    {
        QuarterFigures q4 = TargetRules.Quarter([1_500_000m, 1_500_000m, 1_500_000m], 4_800_000m);

        Assert.Equal(4_500_000m, q4.MonthSum);
        Assert.Equal(4_800_000m, q4.Effective);
        Assert.Equal(300_000m, q4.Difference);
    }

    [Fact]
    public void Quarter_ManualBelow_DifferenceIsNegative()
    {
        Assert.Equal(-500_000m, TargetRules.Quarter([1_000_000m, null, null], 500_000m).Difference);
    }

    [Fact]
    public void Quarter_ManualEqual_NoDifference()
    {
        Assert.Null(TargetRules.Quarter([1_500_000m, 1_500_000m, 1_500_000m], 4_500_000m).Difference);
    }

    [Fact]
    public void Quarter_ManualWithoutMonths_NoDifference_EffectiveIsManual()
    {
        QuarterFigures figures = TargetRules.Quarter([null, null, null], 4_800_000m);

        Assert.Null(figures.MonthSum);
        Assert.Null(figures.Difference);
        Assert.Equal(4_800_000m, figures.Effective);
    }

    [Fact]
    public void Quarter_NoManual_EffectiveIsMonthSum_NoTargetAtAllIsNull()
    {
        Assert.Equal(4_500_000m, TargetRules.Quarter([1_500_000m, 1_500_000m, 1_500_000m], null).Effective);
        Assert.Null(TargetRules.Quarter([null, null, null], null).Effective);
    }

    [Fact]
    public void Changes_UnchangedPeriodsProduceNothing_EachChangeCarriesItsOldValue()
    {
        Target[] current = [month(2026, 11, 1_500_000m), month(2026, 10, 1_500_000m)];

        IReadOnlyList<TargetPeriodChange> changes = TargetRules.Changes(
            current,
            [
                (TargetKind.Month, new DateOnly(2026, 11, 1), null, 1_200_000m),
                (TargetKind.Month, new DateOnly(2026, 12, 1), null, 1_500_000m),
                (TargetKind.Month, new DateOnly(2026, 10, 1), null, 1_500_000m),
            ]
        );

        Assert.Equal(2, changes.Count);
        Assert.Contains(
            changes,
            c => c.Month == new DateOnly(2026, 11, 1) && c.OldAmount == 1_500_000m && c.NewAmount == 1_200_000m
        );
        Assert.Contains(changes, c => c.Month == new DateOnly(2026, 12, 1) && c.OldAmount is null && c.NewAmount == 1_500_000m);
    }

    [Fact]
    public void Changes_RemovingAndRemovedAgain()
    {
        IReadOnlyList<TargetPeriodChange> changes = TargetRules.Changes(
            [month(2026, 1, 0m), month(2026, 2, null)],
            [(TargetKind.Month, new DateOnly(2026, 1, 1), null, null), (TargetKind.Month, new DateOnly(2026, 2, 1), null, null)]
        );

        TargetPeriodChange removed = Assert.Single(changes);
        Assert.Equal(0m, removed.OldAmount);
        Assert.Null(removed.NewAmount);
    }

    [Fact]
    public void Response_YearTotalIgnoresManualQuarter_EmptyQuarterHasNoTarget()
    {
        Organization organization = new() { FiscalYearStartMonth = 1 };
        TargetYearSnapshot snapshot = new(
            3,
            [month(2026, 10, 1_500_000m), month(2026, 11, 1_500_000m), month(2026, 12, 1_500_000m), quarter(4, 4_800_000m)],
            []
        );

        TargetYearResponse response = TargetRules.Response(organization, new FiscalYear(2026, 1), snapshot, [2025, 2026, 2027]);

        Assert.Equal(4_500_000m, response.YearTotal);
        Assert.Equal(12, response.Months.Count);
        Assert.Equal("2026-01", response.Months[0].Period);
        TargetQuarterItem q4 = response.Quarters[3];
        Assert.Equal("2026 Q4", q4.Label);
        Assert.Equal(4_500_000m, q4.MonthSum);
        Assert.Equal(4_800_000m, q4.Effective);
        Assert.Equal(300_000m, q4.Difference);
        Assert.Null(response.Quarters[0].MonthSum);
        Assert.Null(response.Quarters[0].Effective);
        Assert.Equal(3, response.Version);
    }

    [Fact]
    public void SelectableYears_ArePreviousCurrentNext_InTheOrganizationsTimeZone()
    {
        Organization april = new() { FiscalYearStartMonth = 4, TimeZoneId = "Europe/Istanbul" };

        // 2027-03-31 21:30 UTC is already 1 April 2027 in Istanbul: fiscal year 2027.
        Assert.Equal(
            [2026, 2027, 2028],
            TargetRules.SelectableYears(april, new DateTimeOffset(2027, 3, 31, 21, 30, 0, TimeSpan.Zero))
        );
        Assert.Equal(
            [2025, 2026, 2027],
            TargetRules.SelectableYears(april, new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero))
        );
    }

    [Theory]
    [InlineData("2026-11", true)]
    [InlineData("2026-13", false)]
    [InlineData("2026-1", false)]
    [InlineData("abc", false)]
    [InlineData("", false)]
    public void ParsePeriod(string period, bool valid)
    {
        Assert.Equal(valid, TargetRules.ParsePeriod(period).HasValue);
    }
}
