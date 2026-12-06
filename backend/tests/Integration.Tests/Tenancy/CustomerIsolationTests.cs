using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;

namespace Integration.Tests.Tenancy;

/// <summary>D12 / AC-9: an organization never sees or changes another organization's data.</summary>
[Trait("Category", "Integration")]
[Trait("Rule", "D12")]
public class CustomerIsolationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public CustomerIsolationTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    private async Task<(TestUser A, string TokenA, TestUser B, string TokenB, Guid CustomerOfA)> arrangeAsync()
    {
        TestUser a = await _factory.CreateOrganizationWithUserAsync();
        TestUser b = await _factory.CreateOrganizationWithUserAsync();
        string tokenA = (await _client.LoginAsync(a)).AccessToken!;
        string tokenB = (await _client.LoginAsync(b)).AccessToken!;

        HttpResponseMessage created = await _client.SendAsync(
            HttpMethod.Post,
            "/api/customers",
            tokenA,
            new
            {
                title = "A'nın Müşterisi",
                contact = "0212 000 00 00",
                tags = new[] { "vip" },
            }
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Guid id = Guid.Parse((await created.ReadJsonAsync())["id"]!.GetValue<string>());
        return (a, tokenA, b, tokenB, id);
    }

    [Fact]
    public async Task OtherOrganization_DoesNotSeeTheCustomerInTheList()
    {
        (_, string tokenA, _, string tokenB, Guid id) = await arrangeAsync();

        JsonArray listOfB = (await (await _client.GetAsync("/api/customers?PageIndex=0&PageSize=50", tokenB)).ReadJsonAsync())[
            "items"
        ]!.AsArray();
        JsonArray listOfA = (await (await _client.GetAsync("/api/customers?PageIndex=0&PageSize=50", tokenA)).ReadJsonAsync())[
            "items"
        ]!.AsArray();

        Assert.DoesNotContain(listOfB, c => c?["id"]?.GetValue<string>() == id.ToString());
        Assert.Contains(listOfA, c => c?["id"]?.GetValue<string>() == id.ToString());
    }

    [Fact]
    public async Task OtherOrganization_GetById_Gets404()
    {
        (_, _, _, string tokenB, Guid id) = await arrangeAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/customers/{id}", tokenB)).StatusCode);
    }

    [Fact]
    public async Task OtherOrganization_UpdateAndDelete_Get404_AndChangeNothing()
    {
        (_, string tokenA, _, string tokenB, Guid id) = await arrangeAsync();

        HttpResponseMessage update = await _client.SendAsync(
            HttpMethod.Put,
            $"/api/customers/{id}",
            tokenB,
            new { title = "Ele geçirildi" }
        );
        HttpResponseMessage delete = await _client.SendAsync(HttpMethod.Delete, $"/api/customers/{id}", tokenB);

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        HttpResponseMessage ofA = await _client.GetAsync($"/api/customers/{id}", tokenA);
        Assert.Equal(HttpStatusCode.OK, ofA.StatusCode);
        Assert.Equal("A'nın Müşterisi", (await ofA.ReadJsonAsync())["title"]?.GetValue<string>());
    }

    /// <summary>R8: the organization comes only from the session; an organizationId in the body is ignored.</summary>
    [Fact]
    public async Task OrganizationIdInTheBody_IsIgnored()
    {
        (TestUser a, string tokenA, TestUser b, string tokenB, _) = await arrangeAsync();

        HttpResponseMessage created = await _client.SendAsync(
            HttpMethod.Post,
            "/api/customers",
            tokenA,
            new { title = "Sızma denemesi", organizationId = b.OrganizationId }
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Guid id = Guid.Parse((await created.ReadJsonAsync())["id"]!.GetValue<string>());

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/customers/{id}", tokenB)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/customers/{id}", tokenA)).StatusCode);
        Assert.Equal(a.OrganizationId, await organizationOfCustomerAsync(id));
    }

    [Fact]
    public async Task Me_ShowsOnlyTheCallersOrganization()
    {
        (TestUser a, string tokenA, _, _, _) = await arrangeAsync();

        JsonObject me = await (await _client.GetAsync("/api/me", tokenA)).ReadJsonAsync();

        Assert.Equal(a.Id.ToString(), me["userId"]?.GetValue<string>());
    }

    private async Task<Guid> organizationOfCustomerAsync(Guid customerId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        Customer customer = await context
            .Customers.IgnoreQueryFilters()
            .SingleAsync(c => c.Id == customerId, TestContext.Current.CancellationToken);
        return customer.OrganizationId;
    }
}
