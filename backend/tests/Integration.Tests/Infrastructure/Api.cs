using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Integration.Tests.Infrastructure;

/// <summary>The refresh cookie as the server set it (parsed from Set-Cookie; the test client stores no cookies).</summary>
public sealed record RefreshCookie(string Value, string Raw)
{
    public bool HasAttribute(string attribute) =>
        Raw.Split(';').Select(p => p.Trim()).Any(p => p.Equals(attribute, StringComparison.OrdinalIgnoreCase));

    public string? Attribute(string name) =>
        Raw.Split(';')
            .Select(p => p.Trim())
            .Where(p => p.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
            .Select(p => p[(name.Length + 1)..])
            .FirstOrDefault();
}

public sealed record LoginResult(HttpResponseMessage Response, string? AccessToken, RefreshCookie? Cookie);

public static class Api
{
    public const string RefreshCookieName = "refreshToken";

    public static Task<HttpResponseMessage> PostLoginAsync(this HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password }, TestContext.Current.CancellationToken);

    public static async Task<LoginResult> LoginAsync(this HttpClient client, string email, string password)
    {
        HttpResponseMessage response = await client.PostLoginAsync(email, password);
        return await toLoginResultAsync(response);
    }

    public static async Task<LoginResult> LoginAsync(this HttpClient client, TestUser user)
    {
        LoginResult result = await client.LoginAsync(user.Email, user.Password);
        Assert.Equal(HttpStatusCode.OK, result.Response.StatusCode);
        return result;
    }

    public static async Task<LoginResult> RefreshAsync(this HttpClient client, string? refreshToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "/api/auth/refresh");
        if (refreshToken is not null)
            request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshToken}");
        return await toLoginResultAsync(await client.SendAsync(request, TestContext.Current.CancellationToken));
    }

    public static async Task<HttpResponseMessage> LogoutAsync(this HttpClient client, string? refreshToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "/api/auth/logout");
        if (refreshToken is not null)
            request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshToken}");
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static Task<HttpResponseMessage> SendAsync(
        this HttpClient client,
        HttpMethod method,
        string url,
        string? accessToken,
        object? body = null
    )
    {
        HttpRequestMessage request = new(method, url);
        if (accessToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static Task<HttpResponseMessage> GetAsync(this HttpClient client, string url, string? accessToken) =>
        client.SendAsync(HttpMethod.Get, url, accessToken);

    public static async Task<JsonObject> ReadJsonAsync(this HttpResponseMessage response)
    {
        string text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return JsonNode.Parse(text)?.AsObject() ?? throw new InvalidOperationException($"Not a JSON object: {text}");
    }

    public static RefreshCookie? ReadRefreshCookie(this HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? values))
            return null;
        string? raw = values.FirstOrDefault(v => v.StartsWith(RefreshCookieName + "=", StringComparison.Ordinal));
        if (raw is null)
            return null;
        string value = raw[(RefreshCookieName.Length + 1)..].Split(';')[0];
        return new RefreshCookie(Uri.UnescapeDataString(value), raw);
    }

    private static async Task<LoginResult> toLoginResultAsync(HttpResponseMessage response)
    {
        string? accessToken = null;
        if (response.IsSuccessStatusCode)
        {
            JsonObject body = await response.ReadJsonAsync();
            accessToken = body["accessToken"]?.GetValue<string>();
        }
        return new LoginResult(response, accessToken, response.ReadRefreshCookie());
    }

    public static string Compact(JsonNode? node) =>
        node?.ToJsonString(new JsonSerializerOptions { WriteIndented = false }) ?? "null";
}
