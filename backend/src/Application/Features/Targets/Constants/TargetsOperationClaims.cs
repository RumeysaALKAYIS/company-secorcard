namespace Application.Features.Targets.Constants;

public static class TargetsOperationClaims
{
    private const string _section = "Targets";

    /// <summary>Set or change targets — Owner only (docs/security.md "Hedef koy/değiştir"; spec 0003).
    /// Reading targets needs no claim of its own: it is <c>Scorecard.Read</c>.</summary>
    public const string Write = $"{_section}.Write";
}
