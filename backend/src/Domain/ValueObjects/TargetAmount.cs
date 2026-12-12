namespace Domain.ValueObjects;

/// <summary>
/// The rule for a target amount (spec 0002 R4): a whole amount without cents, excluding VAT, in the
/// organization's currency (D11), from 0 to 999.999.999.999. Zero is a valid target.
/// </summary>
public static class TargetAmount
{
    public const decimal Max = 999_999_999_999m;

    public static bool IsValid(decimal amount) => amount >= 0m && amount <= Max && amount == decimal.Truncate(amount);
}
