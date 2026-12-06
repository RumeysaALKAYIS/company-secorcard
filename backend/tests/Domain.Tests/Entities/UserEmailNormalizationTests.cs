using System.Globalization;
using Domain.Entities;

namespace Domain.Tests.Entities;

public class UserEmailNormalizationTests
{
    [Fact]
    public void TrimsAndUpperCases()
    {
        Assert.Equal("AYSE@DEMOKURUM-A.TEST", User.NormalizeEmail("  Ayse@DemoKurum-A.test \t"));
    }

    [Fact]
    public void TurkishCulture_DoesNotTurnIIntoDottedCapitalI()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            // Trap T1: "info".ToUpper() under tr-TR is "İNFO"; the login key must not depend on culture.
            Assert.Equal("INFO@FIRMA.TEST", User.NormalizeEmail("info@firma.test"));
            Assert.Equal(User.NormalizeEmail("INFO@FIRMA.TEST"), User.NormalizeEmail("info@firma.test"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Null_BecomesEmpty()
    {
        Assert.Equal(string.Empty, User.NormalizeEmail(null));
    }
}
