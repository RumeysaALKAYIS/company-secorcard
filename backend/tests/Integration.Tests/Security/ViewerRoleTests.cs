using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;

namespace Integration.Tests.Security;

/// <summary>D13 / AC-8: the Viewer role reads but never writes; editing roles may write.</summary>
[Trait("Category", "Integration")]
[Trait("Rule", "D13")]
public class ViewerRoleTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ViewerRoleTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    private async Task<(string OwnerToken, string ViewerToken, Guid CustomerId)> arrangeAsync()
    {
        TestOrganization organization = await _factory.CreateOrganizationAsync();
        TestUser owner = await _factory.CreateUserAsync(organization, UserRole.Owner);
        TestUser viewer = await _factory.CreateUserAsync(organization, UserRole.Viewer);
        string ownerToken = (await _client.LoginAsync(owner)).AccessToken!;
        string viewerToken = (await _client.LoginAsync(viewer)).AccessToken!;

        HttpResponseMessage created = await _client.SendAsync(
            HttpMethod.Post,
            "/api/customers",
            ownerToken,
            new { title = "Acme A.Ş." }
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Guid id = Guid.Parse((await created.ReadJsonAsync())["id"]!.GetValue<string>());
        return (ownerToken, viewerToken, id);
    }

    [Fact]
    public async Task Viewer_CreateCustomer_Gets403_AndCreatesNothing()
    {
        (string ownerToken, string viewerToken, Guid id) = await arrangeAsync();

        HttpResponseMessage response = await _client.SendAsync(
            HttpMethod.Post,
            "/api/customers",
            viewerToken,
            new { title = "Yeni Müşteri" }
        );

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        JsonObject problem = await response.ReadJsonAsync();
        Assert.Equal("forbidden", problem["code"]?.GetValue<string>());
        Assert.NotNull(problem["correlationId"]);
        JsonArray customers = (
            await (await _client.GetAsync("/api/customers?PageIndex=0&PageSize=50", ownerToken)).ReadJsonAsync()
        )["items"]!.AsArray();
        JsonNode? only = Assert.Single(customers);
        Assert.Equal(id.ToString(), only?["id"]?.GetValue<string>());
    }

    [Fact]
    public async Task Viewer_UpdateAndDeleteCustomer_Get403_AndChangeNothing()
    {
        (string ownerToken, string viewerToken, Guid id) = await arrangeAsync();

        HttpResponseMessage update = await _client.SendAsync(
            HttpMethod.Put,
            $"/api/customers/{id}",
            viewerToken,
            new { title = "Değişti" }
        );
        HttpResponseMessage delete = await _client.SendAsync(HttpMethod.Delete, $"/api/customers/{id}", viewerToken);

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        HttpResponseMessage stillThere = await _client.GetAsync($"/api/customers/{id}", ownerToken);
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
        Assert.Equal("Acme A.Ş.", (await stillThere.ReadJsonAsync())["title"]?.GetValue<string>());
    }

    [Fact]
    public async Task Viewer_CanRead()
    {
        (_, string viewerToken, Guid id) = await arrangeAsync();

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/customers", viewerToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/customers/{id}", viewerToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/scorecard/summary", viewerToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/me", viewerToken)).StatusCode);
    }

    [Theory]
    [InlineData(UserRole.Owner)]
    [InlineData(UserRole.Sales)]
    [InlineData(UserRole.Finance)]
    public async Task EditingRoles_CanCreateUpdateAndDelete(UserRole role)
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync(role);
        string token = (await _client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage created = await _client.SendAsync(
            HttpMethod.Post,
            "/api/customers",
            token,
            new { title = "Beta Ltd." }
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        string id = (await created.ReadJsonAsync())["id"]!.GetValue<string>();

        Assert.Equal(
            HttpStatusCode.OK,
            (await _client.SendAsync(HttpMethod.Put, $"/api/customers/{id}", token, new { title = "Beta Ltd. Şti." })).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await _client.SendAsync(HttpMethod.Delete, $"/api/customers/{id}", token)).StatusCode
        );
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/customers/{id}", token)).StatusCode);
    }
}
