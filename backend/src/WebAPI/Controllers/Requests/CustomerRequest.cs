namespace WebAPI.Controllers.Requests;

/// <summary>
/// Customer create/update body. Deliberately has no organization field: the organization comes
/// only from the access token, anything else in the body is ignored (R8, AC-10).
/// </summary>
public sealed record CustomerRequest(string Title, string? Contact = null, IReadOnlyList<string>? Tags = null);
