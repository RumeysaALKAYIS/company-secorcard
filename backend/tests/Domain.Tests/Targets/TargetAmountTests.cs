using Domain.ValueObjects;

namespace Domain.Tests.Targets;

/// <summary>Spec 0002 R4 / AC-4: a whole amount from 0 to 999.999.999.999.</summary>
public class TargetAmountTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("4500000")]
    [InlineData("999999999999")]
    public void Valid(string amount)
    {
        Assert.True(TargetAmount.IsValid(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1000000000000")]
    [InlineData("12.5")]
    [InlineData("0.01")]
    public void Invalid(string amount)
    {
        Assert.False(TargetAmount.IsValid(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
    }
}
