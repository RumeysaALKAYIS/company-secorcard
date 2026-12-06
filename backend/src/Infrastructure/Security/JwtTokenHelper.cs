using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Application.Services.Tenancy;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using NArchitecture.Core.Security.Encryption;
using NArchitecture.Core.Security.Entities;
using NArchitecture.Core.Security.JWT;

namespace Infrastructure.Security;

/// <summary>
/// Replaces nArchitecture's <c>JwtHelper</c>: same contract, but every time comes from the injected
/// <see cref="TimeProvider"/> and the access token carries the user's organization (<c>org</c>).
/// </summary>
public sealed class JwtTokenHelper : ITokenHelper<Guid, int, Guid>
{
    public const string TokenOptionsSection = "TokenOptions";

    /// <summary>HS512 needs a key of at least 512 bits.</summary>
    public const int MinimumSecurityKeyLength = 64;

    private readonly TokenOptions _tokenOptions;
    private readonly TimeProvider _timeProvider;

    public JwtTokenHelper(IConfiguration configuration, TimeProvider timeProvider)
    {
        _tokenOptions = ReadTokenOptions(configuration);
        _timeProvider = timeProvider;
    }

    public static TokenOptions ReadTokenOptions(IConfiguration configuration)
    {
        TokenOptions options =
            configuration.GetSection(TokenOptionsSection).Get<TokenOptions>()
            ?? throw new InvalidOperationException($"\"{TokenOptionsSection}\" section cannot be found in configuration.");
        if (string.IsNullOrEmpty(options.SecurityKey) || options.SecurityKey.Length < MinimumSecurityKeyLength)
            throw new InvalidOperationException(
                $"TokenOptions:SecurityKey must be configured with at least {MinimumSecurityKeyLength} characters "
                    + "(user-secrets or environment variable, see backend/README.md)."
            );
        return options;
    }

    public AccessToken CreateToken(User<Guid> user, IList<OperationClaim<int>> operationClaims)
    {
        if (user is not Domain.Entities.User tenantUser)
            throw new ArgumentException("Access tokens are issued only for organization users.", nameof(user));

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset expiresAt = now.AddMinutes(_tokenOptions.AccessTokenExpiration);

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7(now).ToString()),
            new(ClaimTypes.NameIdentifier, tenantUser.Id.ToString()),
            new(ClaimTypes.Email, tenantUser.Email),
            new(TenantClaimTypes.Organization, tenantUser.OrganizationId.ToString()),
        ];
        claims.AddRange(operationClaims.Select(c => new Claim(ClaimTypes.Role, c.Name)));

        SigningCredentials signingCredentials = SigningCredentialsHelper.CreateSigningCredentials(
            SecurityKeyHelper.CreateSecurityKey(_tokenOptions.SecurityKey)
        );
        JwtSecurityToken jwt = new(
            issuer: _tokenOptions.Issuer,
            audience: _tokenOptions.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: signingCredentials
        );
        string token = new JwtSecurityTokenHandler().WriteToken(jwt);
        return new AccessToken(token, expiresAt.UtcDateTime);
    }

    public RefreshToken<Guid, Guid> CreateRefreshToken(User<Guid> user, string ipAddress)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        return new RefreshToken<Guid, Guid>
        {
            Id = Guid.CreateVersion7(now),
            UserId = user.Id,
            Token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64)),
            ExpirationDate = now.AddDays(_tokenOptions.RefreshTokenTTL).UtcDateTime,
            CreatedByIp = ipAddress,
        };
    }
}
