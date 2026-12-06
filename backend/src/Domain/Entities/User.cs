using Domain.Tenancy;

namespace Domain.Entities;

public class User : NArchitecture.Core.Security.Entities.User<Guid>, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    /// <summary>Lookup key for login: <see cref="NormalizeEmail"/> of <c>Email</c> (trap T1).</summary>
    public string NormalizedEmail { get; set; } = string.Empty;

    /// <summary>
    /// ADR-0001: the whole PasswordHasher v3 string (format marker, PRF, iteration count, salt,
    /// subkey). The byte[] PasswordHash/PasswordSalt of the nArchitecture base type are not mapped.
    /// </summary>
    public string HashedPassword { get; set; } = string.Empty;

    public virtual Organization Organization { get; set; } = default!;
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = default!;
    public virtual ICollection<OtpAuthenticator> OtpAuthenticators { get; set; } = default!;
    public virtual ICollection<EmailAuthenticator> EmailAuthenticators { get; set; } = default!;

    /// <summary>Trim + culture-invariant upper case; never culture-sensitive (tr-TR i/İ, trap T1).</summary>
    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToUpperInvariant();
}
