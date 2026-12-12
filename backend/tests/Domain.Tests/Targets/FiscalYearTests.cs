using Domain.ValueObjects;

namespace Domain.Tests.Targets;

/// <summary>Spec 0002 AC-1: the twelve months in fiscal order, grouped into quarters.</summary>
public class FiscalYearTests
{
    [Fact]
    public void JanuaryStart_On2026December11_IsFiscalYear2026_JanuaryToDecember()
    {
        FiscalYear year = FiscalYear.For(new DateOnly(2026, 12, 11), startMonth: 1);

        Assert.Equal(2026, year.Year);
        Assert.Equal(new DateOnly(2026, 1, 1), year.Months[0]);
        Assert.Equal(new DateOnly(2026, 12, 1), year.Months[11]);
        Assert.Equal([new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1)], year.MonthsOf(4));
    }

    [Fact]
    public void AprilStart_On2026December11_IsFiscalYear2026_AprilToMarch_Q1IsAprilToJune()
    {
        FiscalYear year = FiscalYear.For(new DateOnly(2026, 12, 11), startMonth: 4);

        Assert.Equal(2026, year.Year);
        Assert.Equal(new DateOnly(2026, 4, 1), year.Months[0]);
        Assert.Equal(new DateOnly(2027, 3, 1), year.Months[11]);
        Assert.Equal([new DateOnly(2026, 4, 1), new DateOnly(2026, 5, 1), new DateOnly(2026, 6, 1)], year.MonthsOf(1));
        Assert.Equal(1, year.QuarterOf(new DateOnly(2026, 6, 1)));
        Assert.Equal(4, year.QuarterOf(new DateOnly(2027, 3, 1)));
    }

    [Fact]
    public void AprilStart_OnMarch2027_IsStillFiscalYear2026()
    {
        Assert.Equal(2026, FiscalYear.For(new DateOnly(2027, 3, 31), startMonth: 4).Year);
    }

    [Fact]
    public void Months_AreTwelveDistinctFirstDays()
    {
        IReadOnlyList<DateOnly> months = new FiscalYear(2026, 10).Months;

        Assert.Equal(12, months.Distinct().Count());
        Assert.All(months, m => Assert.Equal(1, m.Day));
    }

    [Theory]
    [InlineData(2026, 1, 1, true)]
    [InlineData(2026, 12, 1, true)]
    [InlineData(2027, 1, 1, false)]
    [InlineData(2025, 12, 1, false)]
    [InlineData(2026, 5, 2, false)]
    public void ContainsMonth_OnlyFirstDaysOfItsMonths(int year, int month, int day, bool expected)
    {
        Assert.Equal(expected, new FiscalYear(2026, 1).ContainsMonth(new DateOnly(year, month, day)));
    }

    [Fact]
    public void PreviousAndNext_KeepTheStartMonth()
    {
        FiscalYear year = new(2026, 4);

        Assert.Equal(new FiscalYear(2025, 4), year.Previous);
        Assert.Equal(new FiscalYear(2027, 4), year.Next);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void InvalidStartMonth_Throws(int startMonth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FiscalYear(2026, startMonth));
    }
}
