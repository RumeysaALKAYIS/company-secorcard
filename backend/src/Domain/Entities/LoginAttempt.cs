using NArchitecture.Core.Persistence.Repositories;

namespace Domain.Entities;

/// <summary>
/// A failed login for a normalized email — registered or not (R3). Not tenant data: it exists
/// before any user (or organization) is known, so it carries no OrganizationId.
/// </summary>
public class LoginAttempt : Entity<Guid>
{
    public string NormalizedEmail { get; set; } = string.Empty;
    public DateTimeOffset AttemptedAt { get; set; }
}
