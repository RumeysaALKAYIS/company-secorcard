using System.Net;
using System.Text.Json.Nodes;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;

namespace Integration.Tests.Security;

/// <summary>
/// Review 1 L-2: a session that is no longer valid (its user was removed) answers 401 — the client
/// must sign in again — never 403, which is reserved for a missing operation claim.
/// </summary>
[Trait("Category", "Integration")]
public class SessionInvalidTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public SessionInvalidTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    [Fact]
    public async Task SoftDeletedUser_WithStillValidAccessToken_MeReturns401()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        string accessToken = (await _client.LoginAsync(user)).AccessToken!;
        await softDeleteAsync(user);

        HttpResponseMessage response = await _client.GetAsync("/api/me", accessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonObject problem = await response.ReadJsonAsync();
        Assert.Equal("unauthenticated", problem["code"]?.GetValue<string>());
        Assert.Equal("Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.", problem["detail"]?.GetValue<string>());
    }

    /// <summary>
    /// A wrong password is "credentials invalid" (401) even when the request also carries a valid
    /// access token — never 403 — and the body is the same as without the header.
    /// </summary>
    [Fact]
    public async Task WrongPassword_WithValidBearerHeader_ReturnsTheSame401AsWithout()
    {
        TestUser user = await _factory.CreateOrganizationWithUserAsync();
        string accessToken = (await _client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage withHeader = await _client.SendAsync(
            HttpMethod.Post,
            "/api/auth/login",
            accessToken,
            new { email = user.Email, password = "Yanlis-Parola-1!" }
        );
        HttpResponseMessage withoutHeader = await _client.PostLoginAsync(user.Email, "Yanlis-Parola-2!");

        Assert.Equal(HttpStatusCode.Unauthorized, withHeader.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, withoutHeader.StatusCode);
        Assert.Equal(
            Api.Compact(withoutCorrelationId(await withoutHeader.ReadJsonAsync())),
            Api.Compact(withoutCorrelationId(await withHeader.ReadJsonAsync()))
        );
    }

    /// <summary>Contrast: a valid session without the operation claim stays 403.</summary>
    [Fact]
    public async Task MissingOperationClaim_StaysForbidden()
    {
        TestUser viewer = await _factory.CreateOrganizationWithUserAsync(UserRole.Viewer);
        string accessToken = (await _client.LoginAsync(viewer)).AccessToken!;

        HttpResponseMessage response = await _client.SendAsync(
            HttpMethod.Post,
            "/api/customers",
            accessToken,
            new { title = "Yeni Müşteri" }
        );

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("forbidden", (await response.ReadJsonAsync())["code"]?.GetValue<string>());
    }

    private static JsonObject withoutCorrelationId(JsonObject problem)
    {
        JsonObject copy = problem.DeepClone().AsObject();
        Assert.NotNull(copy["correlationId"]);
        copy.Remove("correlationId");
        return copy;
    }

    private async Task softDeleteAsync(TestUser user)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        User entity = await context
            .Users.IgnoreQueryFilters()
            .SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);
        entity.DeletedDate = _factory.Clock.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
