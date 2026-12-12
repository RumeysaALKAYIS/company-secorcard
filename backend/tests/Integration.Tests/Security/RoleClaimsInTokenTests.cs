using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.Features.Targets.Constants;
using Domain.Entities;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Security;

/// <summary>
/// Spec 0003: the operation claims a role gets are written into the access token at login
/// (docs/security.md, role → operation claim mapping). Targets.Write is the owner's alone.
/// </summary>
[Trait("Category", "Integration")]
[Trait("Rule", "D13")]
public class RoleClaimsInTokenTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public RoleClaimsInTokenTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    private async Task<string[]> operationClaimsAfterLoginAsync(UserRole role)
    {
        TestOrganization organization = await _factory.CreateOrganizationAsync();
        TestUser user = await _factory.CreateUserAsync(organization, role);
        LoginResult login = await _client.LoginAsync(user);
        Assert.NotNull(login.AccessToken);

        // The handler may write ClaimTypes.Role as its short JWT name "role"; accept either spelling.
        return new JwtSecurityTokenHandler()
            .ReadJwtToken(login.AccessToken)
            .Claims.Where(c => c.Type is ClaimTypes.Role or "role")
            .Select(c => c.Value)
            .ToArray();
    }

    [Fact]
    public async Task OwnerToken_CarriesTargetsWrite()
    {
        string[] claims = await operationClaimsAfterLoginAsync(UserRole.Owner);
        Assert.Contains(TargetsOperationClaims.Write, claims);
    }

    [Theory]
    [InlineData(UserRole.Sales)]
    [InlineData(UserRole.Finance)]
    [InlineData(UserRole.Viewer)]
    public async Task NonOwnerTokens_LackTargetsWrite(UserRole role)
    {
        string[] claims = await operationClaimsAfterLoginAsync(role);
        Assert.NotEmpty(claims); // the token does carry this role's claims — just not Targets.Write
        Assert.DoesNotContain(TargetsOperationClaims.Write, claims);
    }
}
