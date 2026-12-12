namespace Domain.ValueObjects;

/// <summary>
/// An organization's fiscal year: twelve months from its start month. Named after the calendar year
/// in which it starts, like <see cref="FiscalQuarter"/> (start month April: April 2026 – March 2027
/// is fiscal year 2026).
/// </summary>
public readonly record struct FiscalYear
{
    public int Year { get; }

    /// <summary>1 = January … 12 = December.</summary>
    public int StartMonth { get; }

    public FiscalYear(int year, int startMonth)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(startMonth, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(startMonth, 12);
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, 9998);
        Year = year;
        StartMonth = startMonth;
    }

    public static FiscalYear For(DateOnly date, int startMonth) =>
        new(FiscalQuarter.For(date, startMonth).FiscalYear, startMonth);

    /// <summary>The first day of each of the twelve months, in fiscal order.</summary>
    public IReadOnlyList<DateOnly> Months
    {
        get
        {
            DateOnly first = new(Year, StartMonth, 1);
            return Enumerable.Range(0, 12).Select(first.AddMonths).ToArray();
        }
    }

    /// <summary>The first days of the three months of quarter 1 … 4.</summary>
    public IReadOnlyList<DateOnly> MonthsOf(int quarter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(quarter, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quarter, 4);
        return Months.Skip((quarter - 1) * 3).Take(3).ToArray();
    }

    /// <summary>True when <paramref name="month"/> is the first day of one of this year's months.</summary>
    public bool ContainsMonth(DateOnly month) => month.Day == 1 && Months.Contains(month);

    /// <summary>The quarter (1 … 4) a month of this year falls in.</summary>
    public int QuarterOf(DateOnly month) => FiscalQuarter.For(month, StartMonth).Quarter;

    public FiscalYear Previous => new(Year - 1, StartMonth);
    public FiscalYear Next => new(Year + 1, StartMonth);

    public override string ToString() => Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
