using Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NArchitecture.Core.Security.Encryption;
using NArchitecture.Core.Security.JWT;

namespace WebAPI.Security;

/// <summary>
/// Access token validation, configured lazily from configuration (so tests and hosts can supply
/// the signing key from any source). Lifetime is checked against the injected
/// <see cref="TimeProvider"/>, the same clock that issued the token.
/// </summary>
public sealed class JwtBearerOptionsSetup : IConfigureNamedOptions<JwtBearerOptions>
{
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _timeProvider;

    public JwtBearerOptionsSetup(IConfiguration configuration, TimeProvider timeProvider)
    {
        _configuration = configuration;
        _timeProvider = timeProvider;
    }

    public void Configure(string? name, JwtBearerOptions options)
    {
        if (name != JwtBearerDefaults.AuthenticationScheme)
            return;
        Configure(options);
    }

    public void Configure(JwtBearerOptions options)
    {
        TokenOptions tokenOptions = JwtTokenHelper.ReadTokenOptions(_configuration);
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidIssuer = tokenOptions.Issuer,
            ValidAudience = tokenOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = SecurityKeyHelper.CreateSecurityKey(tokenOptions.SecurityKey),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha512Signature, SecurityAlgorithms.HmacSha512],
            ClockSkew = TimeSpan.Zero,
            LifetimeValidator = validateLifetime,
        };
    }

    private bool validateLifetime(
        DateTime? notBefore,
        DateTime? expires,
        SecurityToken securityToken,
        TokenValidationParameters validationParameters
    )
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        if (expires is null || expires.Value.ToUniversalTime() <= now)
            return false;
        return notBefore is null || notBefore.Value.ToUniversalTime() <= now;
    }
}
