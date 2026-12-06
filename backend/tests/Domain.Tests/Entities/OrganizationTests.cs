using Domain.Entities;

namespace Domain.Tests.Entities;

public class OrganizationTests
{
    [Fact]
    [Trait("Rule", "D6")]
    public void Today_IsComputedInTheOrganizationTimeZone()
    {
        Organization organization = new() { TimeZoneId = "Europe/Istanbul", FiscalYearStartMonth = 1 };
        // 21:30 UTC on 31 December is already 00:30 on 1 January in Istanbul (UTC+3).
        DateTimeOffset utcNow = new(2026, 12, 31, 21, 30, 0, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2027, 1, 1), organization.TodayAt(utcNow));
        Assert.Equal("2027 Q1", organization.CurrentQuarterAt(utcNow).Label);
    }

    [Fact]
    public void DemoOrganization_OnSpecDate_IsIn2026Q4()
    {
        Organization organization = new() { Name = "Demo Kurum A" };

        Assert.Equal("Europe/Istanbul", organization.TimeZoneId);
        Assert.Equal(1, organization.FiscalYearStartMonth);
        Assert.Equal("2026 Q4", organization.CurrentQuarterAt(new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero)).Label);
    }
}
