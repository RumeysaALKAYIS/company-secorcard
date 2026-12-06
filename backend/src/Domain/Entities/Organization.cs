using Domain.ValueObjects;
using NArchitecture.Core.Persistence.Repositories;

namespace Domain.Entities;

/// <summary>The tenant: owns all data. Single currency, fiscal year start month, time zone.</summary>
public class Organization : Entity<Guid>
{
    public const string DefaultTimeZoneId = "Europe/Istanbul";
    public const string DefaultCurrency = "TRY";

    public string Name { get; set; } = string.Empty;
    public string Currency { get; set; } = DefaultCurrency;

    /// <summary>1 = January … 12 = December.</summary>
    public int FiscalYearStartMonth { get; set; } = 1;

    /// <summary>IANA time zone id used to compute "today" for this organization (D6).</summary>
    public string TimeZoneId { get; set; } = DefaultTimeZoneId;

    public virtual ICollection<User> Users { get; set; } = default!;

    /// <summary>"Today" in the organization's time zone (D6); <paramref name="utcNow"/> comes from a TimeProvider.</summary>
    public DateOnly TodayAt(DateTimeOffset utcNow)
    {
        TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utcNow, timeZone).DateTime);
    }

    public FiscalQuarter CurrentQuarterAt(DateTimeOffset utcNow) => FiscalQuarter.For(TodayAt(utcNow), FiscalYearStartMonth);
}
