using Domain.Entities;

namespace Application.Services.Security;

/// <summary>
/// ADR-0001: password hashing and verification (PBKDF2-HMAC-SHA512, ≥100.000 iterations,
/// constant-time comparison). nArchitecture's HashingHelper is never used for passwords.
/// </summary>
public interface IPasswordService
{
    /// <summary>Returns the self-describing hash string stored in <see cref="User.HashedPassword"/>.</summary>
    string Hash(User user, string password);

    /// <summary>Verifies <paramref name="password"/> against <see cref="User.HashedPassword"/>.</summary>
    PasswordCheckResult Verify(User user, string password);

    /// <summary>
    /// Spends the same work as <see cref="Verify"/> for an unknown email, so response timing does
    /// not reveal whether an email is registered (AC-2).
    /// </summary>
    void VerifyAgainstDummy(string password);
}

public enum PasswordCheckResult
{
    Failed = 0,
    Success = 1,

    /// <summary>Correct, but stored with weaker parameters: re-hash and store.</summary>
    SuccessRehashNeeded = 2,
}
