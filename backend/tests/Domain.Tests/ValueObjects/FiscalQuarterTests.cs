using Domain.ValueObjects;

namespace Domain.Tests.ValueObjects;

public class FiscalQuarterTests
{
    [Fact]
    public void JanuaryStart_December6_2026_IsQ4Of2026()
    {
        FiscalQuarter quarter = FiscalQuarter.For(new DateOnly(2026, 12, 6), fiscalYearStartMonth: 1);

        Assert.Equal(2026, quarter.FiscalYear);
        Assert.Equal(4, quarter.Quarter);
        Assert.Equal("2026 Q4", quarter.Label);
    }

    [Theory]
    [InlineData(2026, 1, 1, 1, "2026 Q1")]
    [InlineData(2026, 3, 31, 1, "2026 Q1")]
    [InlineData(2026, 4, 1, 1, "2026 Q2")]
    [InlineData(2026, 9, 30, 1, "2026 Q3")]
    [InlineData(2026, 4, 1, 4, "2026 Q1")]
    [InlineData(2026, 3, 31, 4, "2025 Q4")]
    [InlineData(2026, 12, 6, 4, "2026 Q3")]
    [InlineData(2027, 1, 15, 10, "2026 Q2")]
    public void FiscalStartMonth_ShiftsYearAndQuarter(int year, int month, int day, int startMonth, string expected)
    {
        Assert.Equal(expected, FiscalQuarter.For(new DateOnly(year, month, day), startMonth).Label);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void InvalidStartMonth_Throws(int startMonth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FiscalQuarter.For(new DateOnly(2026, 1, 1), startMonth));
    }
}
