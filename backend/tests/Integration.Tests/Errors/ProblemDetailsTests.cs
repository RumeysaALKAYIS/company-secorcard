using System.Net;
using System.Reflection;
using System.Text.Json.Nodes;
using Application.Services.Repositories;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Integration.Tests.Errors;

/// <summary>AC-10: errors are ProblemDetails with a correlation id; unexpected ones never reveal internals — in any environment.</summary>
[Trait("Category", "Integration")]
public class ProblemDetailsTests
{
    private const string SecretSql = "SELECT \"PasswordHash\" FROM \"Users\" -- secret_table";

    public static TheoryData<string> Environments => new() { "Production", "Development" };

    private static async Task<CustomApiFactory> createFactoryAsync(string environment) =>
        new(
            environment,
            // Development seeds demo data at startup: give it its own database and a seed password.
            connectionString: environment == "Development" ? await TestDatabase.Current.CreateMigratedDatabaseAsync() : null,
            settings: new Dictionary<string, string?> { ["DevelopmentSeed:Password"] = "Dev-Only-Test-Parola-1!" },
            configureServices: services =>
            {
                services.RemoveAll<ICustomerRepository>();
                services.AddScoped(_ => ExplodingRepository.Create<ICustomerRepository>());
            }
        );

    [Theory]
    [MemberData(nameof(Environments))]
    public async Task UnexpectedError_Returns500ProblemWithCorrelationId_AndNoInternals(string environment)
    {
        await using CustomApiFactory factory = await createFactoryAsync(environment);
        HttpClient client = factory.CreateApiClient();
        TestUser user = await factory.CreateOrganizationWithUserAsync();
        string token = (await client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage response = await client.GetAsync("/api/customers", token);
        string raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonObject problem = JsonNode.Parse(raw)!.AsObject();
        Assert.Equal(500, problem["status"]?.GetValue<int>());
        Assert.Equal("unexpected_error", problem["code"]?.GetValue<string>());
        string correlationId = problem["correlationId"]!.GetValue<string>();
        Assert.False(string.IsNullOrWhiteSpace(correlationId));
        Assert.Equal(correlationId, response.Headers.GetValues("X-Correlation-Id").Single());

        Assert.DoesNotContain("SELECT", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret_table", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PasswordHash", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", raw, StringComparison.Ordinal);
        Assert.DoesNotContain(" at ", raw, StringComparison.Ordinal);
        Assert.DoesNotContain(".cs", raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NotFound_IsProblemWithCorrelationId()
    {
        await using ApiFactory factory = new();
        HttpClient client = factory.CreateApiClient();
        TestUser user = await factory.CreateOrganizationWithUserAsync();
        string token = (await client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage response = await client.GetAsync($"/api/customers/{Guid.CreateVersion7()}", token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonObject problem = await response.ReadJsonAsync();
        Assert.Equal("Müşteri bulunamadı.", problem["detail"]?.GetValue<string>());
        Assert.NotNull(problem["correlationId"]);
    }

    [Fact]
    public async Task ValidationError_IsProblemWithFieldErrors()
    {
        await using ApiFactory factory = new();
        HttpClient client = factory.CreateApiClient();
        TestUser user = await factory.CreateOrganizationWithUserAsync(UserRole.Owner);
        string token = (await client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage response = await client.SendAsync(HttpMethod.Post, "/api/customers", token, new { title = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonObject problem = await response.ReadJsonAsync();
        Assert.NotNull(problem["errors"]);
        Assert.NotNull(problem["correlationId"]);
    }

    [Fact]
    public async Task InvalidPaging_IsValidationProblem()
    {
        await using ApiFactory factory = new();
        HttpClient client = factory.CreateApiClient();
        TestUser user = await factory.CreateOrganizationWithUserAsync();
        string token = (await client.LoginAsync(user)).AccessToken!;

        HttpResponseMessage response = await client.GetAsync("/api/customers?pageSize=1000", token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation_failed", (await response.ReadJsonAsync())["code"]?.GetValue<string>());
    }

    /// <summary>A repository whose every call fails like a database error carrying SQL in its message.</summary>
    public class ExplodingRepository : DispatchProxy
    {
        public static T Create<T>()
            where T : class => DispatchProxy.Create<T, ExplodingRepository>();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            throw new InvalidOperationException($"Npgsql failure while executing: {SecretSql}");
    }
}
