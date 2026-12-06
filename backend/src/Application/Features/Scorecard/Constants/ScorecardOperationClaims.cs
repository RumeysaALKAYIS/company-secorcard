namespace Application.Features.Scorecard.Constants;

public static class ScorecardOperationClaims
{
    private const string _section = "Scorecard";

    /// <summary>Read the scorecard — every role.</summary>
    public const string Read = $"{_section}.Read";
}
