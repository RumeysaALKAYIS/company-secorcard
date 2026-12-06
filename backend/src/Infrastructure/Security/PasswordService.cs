using Application.Services.Security;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Infrastructure.Security;

/// <summary>
/// ADR-0001: ASP.NET Core <see cref="PasswordHasher{TUser}"/> in Identity v3 format —
/// PBKDF2 with HMAC-SHA512, a random 128-bit salt, <see cref="IterationCount"/> iterations and a
/// constant-time comparison; format, PRF and iteration count travel inside the stored string.
/// </summary>
public sealed class PasswordService : IPasswordService
{
    /// <summary>ADR-0001 floor is 100.000; raising it re-hashes users on their next login.</summary>
    public const int IterationCount = 100_000;

    private static readonly PasswordHasher<User> _hasher = new(
        Options.Create(
            new PasswordHasherOptions
            {
                CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
                IterationCount = IterationCount,
            }
        )
    );

    private static readonly Lazy<string> _dummyHash = new(() => _hasher.HashPassword(new User(), Guid.NewGuid().ToString()));

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public PasswordCheckResult Verify(User user, string password)
    {
        if (string.IsNullOrEmpty(user.HashedPassword))
            return PasswordCheckResult.Failed;

        PasswordVerificationResult result;
        try
        {
            result = _hasher.VerifyHashedPassword(user, user.HashedPassword, password);
        }
        catch (FormatException)
        {
            return PasswordCheckResult.Failed;
        }

        return result switch
        {
            PasswordVerificationResult.Success => PasswordCheckResult.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheckResult.SuccessRehashNeeded,
            _ => PasswordCheckResult.Failed,
        };
    }

    public void VerifyAgainstDummy(string password) =>
        _hasher.VerifyHashedPassword(new User(), _dummyHash.Value, password ?? string.Empty);
}
