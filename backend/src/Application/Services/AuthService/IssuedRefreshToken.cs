using System.Security.Cryptography;
using System.Text;

namespace Application.Services.AuthService;

/// <summary>
/// A refresh token as handed to the client (only into the httpOnly cookie). The database never sees
/// <see cref="Token"/>: it stores <see cref="RefreshTokenHash.Of"/> of it (review 1 L-5).
/// </summary>
public sealed record IssuedRefreshToken(string Token, DateTime ExpirationDate);

/// <summary>Refresh tokens are stored and looked up by their SHA-256 hash (uppercase hex).</summary>
public static class RefreshTokenHash
{
    public static string Of(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
