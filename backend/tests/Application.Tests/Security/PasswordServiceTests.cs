using System.Buffers.Binary;
using Application.Services.Security;
using Domain.Entities;
using Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Application.Tests.Security;

/// <summary>ADR-0001 / AC-12: PBKDF2-HMAC-SHA512, ≥100.000 iterations, never plaintext or a single-round digest.</summary>
public class PasswordServiceTests
{
    private const string Password = "Gizli-Parola-2026!";

    private readonly PasswordService _service = new();
    private readonly User _user = new() { Id = Guid.CreateVersion7(), Email = "ayse@demokurum-a.test" };

    [Fact]
    public void Hash_IsIdentityV3Pbkdf2HmacSha512_WithAtLeast100000Iterations()
    {
        byte[] stored = Convert.FromBase64String(_service.Hash(_user, Password));

        // Identity v3 layout: 0x01 | PRF (uint32 BE) | iterations (uint32 BE) | salt length | salt | subkey.
        Assert.Equal(0x01, stored[0]);
        Assert.Equal((uint)KeyDerivationPrfSha512, BinaryPrimitives.ReadUInt32BigEndian(stored.AsSpan(1, 4)));
        Assert.True(BinaryPrimitives.ReadUInt32BigEndian(stored.AsSpan(5, 4)) >= 100_000);
        uint saltLength = BinaryPrimitives.ReadUInt32BigEndian(stored.AsSpan(9, 4));
        Assert.True(saltLength >= 16);
        Assert.Equal(13 + (int)saltLength + 32, stored.Length);
    }

    /// <summary>Microsoft.AspNetCore.Cryptography.KeyDerivation.KeyDerivationPrf.HMACSHA512.</summary>
    private const int KeyDerivationPrfSha512 = 2;

    [Fact]
    public void Hash_IsSaltedAndContainsNoPlaintext()
    {
        string first = _service.Hash(_user, Password);
        string second = _service.Hash(_user, Password);

        Assert.NotEqual(first, second);
        Assert.DoesNotContain(Password, first, StringComparison.Ordinal);
        // A single-round SHA-512/HMAC-SHA512 digest is 64 bytes; the stored value is the v3 envelope.
        Assert.NotEqual(64, Convert.FromBase64String(first).Length);
    }

    [Fact]
    public void Verify_CorrectPassword_Succeeds()
    {
        _user.HashedPassword = _service.Hash(_user, Password);

        Assert.Equal(PasswordCheckResult.Success, _service.Verify(_user, Password));
    }

    [Theory]
    [InlineData("gizli-parola-2026!")]
    [InlineData("")]
    [InlineData("Gizli-Parola-2026! ")]
    public void Verify_WrongPassword_Fails(string attempt)
    {
        _user.HashedPassword = _service.Hash(_user, Password);

        Assert.Equal(PasswordCheckResult.Failed, _service.Verify(_user, attempt));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-base64!")]
    [InlineData("AQ==")]
    public void Verify_MissingOrMalformedHash_Fails(string stored)
    {
        _user.HashedPassword = stored;

        Assert.Equal(PasswordCheckResult.Failed, _service.Verify(_user, Password));
    }

    [Fact]
    public void Verify_WeakerStoredParameters_AsksForRehash()
    {
        PasswordHasher<User> weaker = new(Options.Create(new PasswordHasherOptions { IterationCount = 10_000 }));
        _user.HashedPassword = weaker.HashPassword(_user, Password);

        Assert.Equal(PasswordCheckResult.SuccessRehashNeeded, _service.Verify(_user, Password));
    }

    [Fact]
    public void IterationCount_MeetsAdrFloor()
    {
        Assert.True(PasswordService.IterationCount >= 100_000);
    }
}
