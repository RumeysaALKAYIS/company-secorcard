using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using Integration.Tests.Infrastructure;
using Microsoft.IdentityModel.Tokens;

namespace Integration.Tests.Security;

/// <summary>AC-7: every non-auth endpoint needs a valid session.</summary>
[Trait("Category", "Integration")]
public class EndpointAuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public EndpointAuthTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    public static TheoryData<string, string> ProtectedEndpoints =>
        new()
        {
            { "GET", "/api/me" },
            { "GET", "/api/scorecard/summary" },
            { "GET", "/api/customers" },
            { "GET", $"/api/customers/{Guid.CreateVersion7()}" },
            { "POST", "/api/customers" },
            { "PUT", $"/api/customers/{Guid.CreateVersion7()}" },
            { "DELETE", $"/api/customers/{Guid.CreateVersion7()}" },
        };

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task Anonymous_Gets401(string method, string url)
    {
        HttpResponseMessage response = await _client.SendAsync(
            new HttpMethod(method),
            url,
            accessToken: null,
            body: method is "POST" or "PUT" ? new { title = "X" } : null
        );

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task TokenSignedWithAnotherKey_Gets401(string method, string url)
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        string forged = forgeToken(user, "an-attacker-key-that-is-long-enough-for-hs512-0123456789-abcdefghijklmnop");

        HttpResponseMessage response = await _client.SendAsync(new HttpMethod(method), url, forged);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MalformedBearerToken_Gets401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/me", "not.a.jwt")).StatusCode);
    }

    [Fact]
    public async Task AuthEndpoints_AreReachableAnonymously()
    {
        HttpResponseMessage login = await _client.PostLoginAsync(TestData.UniqueEmail("anon"), "x");

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode); // answered by the handler, not blocked
        Assert.Equal("E-posta veya parola hatalı.", (await login.ReadJsonAsync())["detail"]?.GetValue<string>());
    }

    private string forgeToken(TestUser user, string key)
    {
        DateTime now = _factory.Clock.GetUtcNow().UtcDateTime;
        JwtSecurityToken token = new(
            issuer: "secorcard",
            audience: "secorcard",
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim("org", user.OrganizationId.ToString()),
                new Claim(ClaimTypes.Role, "Customers.Read"),
            ],
            notBefore: now,
            expires: now.AddMinutes(15),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha512Signature
            )
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
