namespace WebAPI.Controllers.Requests;

/// <summary>
/// Targets save body (spec 0002): the version the screen was loaded at and only the changed
/// periods; a null amount removes that period's target. No organization field: it comes only from
/// the access token.
/// </summary>
public sealed record SaveTargetsRequest(
    int? Version,
    IReadOnlyList<MonthTargetRequest>? Months = null,
    IReadOnlyList<QuarterTargetRequest>? Quarters = null
);

/// <summary>A month ("YYYY-MM") and its new target, or null to remove it.</summary>
public sealed record MonthTargetRequest(string Period, decimal? Amount);

/// <summary>A quarter (1 … 4) and its new manual target, or null to remove it.</summary>
public sealed record QuarterTargetRequest(int Quarter, decimal? Amount);
