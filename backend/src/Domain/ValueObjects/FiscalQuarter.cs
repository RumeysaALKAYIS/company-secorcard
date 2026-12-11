namespace Domain.ValueObjects;

/// <summary>
/// A quarter of an organization's fiscal year. The fiscal year is named after the calendar year in
/// which it starts (start month April: April 2026 – March 2027 is fiscal year 2026).
/// </summary>
public readonly record struct FiscalQuarter
{
    public int FiscalYear { get; }

    /// <summary>1 … 4.</summary>
    public int Quarter { get; }

    public FiscalQuarter(int fiscalYear, int quarter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(quarter, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quarter, 4);
        FiscalYear = fiscalYear;
        Quarter = quarter;
    }

    public static FiscalQuarter For(DateOnly date, int fiscalYearStartMonth)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(fiscalYearStartMonth, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fiscalYearStartMonth, 12);

        int monthsIntoFiscalYear = (date.Month - fiscalYearStartMonth + 12) % 12;
        int fiscalYear = date.Month >= fiscalYearStartMonth ? date.Year : date.Year - 1;
        return new FiscalQuarter(fiscalYear, (monthsIntoFiscalYear / 3) + 1);
    }

    /// <summary>Culture-independent label, e.g. "2026 Q4".</summary>
    public string Label => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{FiscalYear} Q{Quarter}");

    public override string ToString() => Label;
}
