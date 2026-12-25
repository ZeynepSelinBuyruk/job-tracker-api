using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobTracker.Api.Applications;
using JobTracker.Api.Auth;

namespace JobTracker.Api.Tests;

public static class TestClient
{
    public const string Password = "Test-password-1";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    public static async Task<HttpClient> CreateSignedInClientAsync(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var tokens = await client.RegisterAsync(NewEmail());
        client.UseToken(tokens.AccessToken);
        return client;
    }

    public static async Task<TokenResponse> RegisterAsync(this HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password }, Ct);
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<TokenResponse>();
    }

    public static void UseToken(this HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    public static async Task<ApplicationResponse> AddApplicationAsync(
        this HttpClient client,
        string company = "Acme",
        string position = "Backend Developer",
        string type = "Job",
        string appliedOn = "2026-03-10",
        string status = "Applied")
    {
        var response = await client.PostAsJsonAsync(
            "/api/applications", new { company, position, type, appliedOn, status }, Ct);
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<ApplicationResponse>();
    }

    public static async Task<T> GetAsync<T>(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url, Ct);
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<T>();
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
}
