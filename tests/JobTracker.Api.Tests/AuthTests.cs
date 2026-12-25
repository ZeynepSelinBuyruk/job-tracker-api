using System.Net;
using System.Net.Http.Json;
using JobTracker.Api.Auth;
using Microsoft.AspNetCore.Hosting;

namespace JobTracker.Api.Tests;

public class AuthTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/applications")]
    [InlineData("POST", "/api/applications")]
    [InlineData("GET", "/api/applications/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/applications/00000000-0000-0000-0000-000000000001/history")]
    [InlineData("PUT", "/api/applications/00000000-0000-0000-0000-000000000001")]
    [InlineData("PATCH", "/api/applications/00000000-0000-0000-0000-000000000001/status")]
    [InlineData("DELETE", "/api/applications/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/statistics")]
    public async Task Endpoints_require_a_signed_in_user(string method, string url)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registered_user_can_log_in_and_use_the_token()
    {
        var email = TestClient.NewEmail();
        await _client.RegisterAsync(email);

        var login = await LoginAsync(email, TestClient.Password);
        _client.UseToken((await login.ReadAsync<TokenResponse>()).AccessToken);
        var response = await _client.GetAsync("/api/applications", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var tokens = await _client.RegisterAsync(TestClient.NewEmail());
        var parts = tokens.AccessToken.Split('.');
        parts[2] = new string(parts[2].Reverse().ToArray());
        _client.UseToken(string.Join('.', parts));

        var response = await _client.GetAsync("/api/applications", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", TestClient.Password)]
    [InlineData("someone@example.com", "short1A")]
    [InlineData("someone@example.com", "nouppercase1")]
    public async Task Register_rejects_invalid_input(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new { email, password }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_an_email_that_is_taken_in_any_letter_case()
    {
        var email = TestClient.NewEmail();
        await _client.RegisterAsync(email);

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", new { email = email.ToUpperInvariant(), password = TestClient.Password }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_look_the_same()
    {
        var email = TestClient.NewEmail();
        await _client.RegisterAsync(email);

        var wrongPassword = await LoginAsync(email, "Wrong-password-1");
        var unknownEmail = await LoginAsync(TestClient.NewEmail(), TestClient.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await TitleOf(wrongPassword), await TitleOf(unknownEmail));
    }

    [Fact]
    public async Task Account_locks_after_five_wrong_passwords()
    {
        var email = TestClient.NewEmail();
        await _client.RegisterAsync(email);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LoginAsync(email, "Wrong-password-1");
        }

        var response = await LoginAsync(email, TestClient.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_token_gives_a_new_pair()
    {
        var tokens = await _client.RegisterAsync(TestClient.NewEmail());

        var response = await RefreshAsync(tokens.RefreshToken);
        var renewed = await response.ReadAsync<TokenResponse>();
        _client.UseToken(renewed.AccessToken);

        Assert.NotEqual(tokens.RefreshToken, renewed.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/applications", Ct)).StatusCode);
    }

    [Fact]
    public async Task Reusing_a_refresh_token_ends_every_session()
    {
        var tokens = await _client.RegisterAsync(TestClient.NewEmail());
        var renewed = await (await RefreshAsync(tokens.RefreshToken)).ReadAsync<TokenResponse>();

        var reused = await RefreshAsync(tokens.RefreshToken);
        var afterReuse = await RefreshAsync(renewed.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Refresh_token_stops_working_after_logout()
    {
        var tokens = await _client.RegisterAsync(TestClient.NewEmail());

        var logout = await _client.PostAsJsonAsync("/api/auth/logout", new { tokens.RefreshToken }, Ct);
        var refresh = await RefreshAsync(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Too_many_auth_requests_are_rejected()
    {
        await using var limited = factory.WithWebHostBuilder(
            builder => builder.UseSetting("RateLimiting:AuthRequestsPerMinute", "2"));
        var client = limited.CreateClient();
        var body = new { email = "someone@example.com", password = "Wrong-password-1" };

        await client.PostAsJsonAsync("/api/auth/login", body, Ct);
        await client.PostAsJsonAsync("/api/auth/login", body, Ct);
        var third = await client.PostAsJsonAsync("/api/auth/login", body, Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { email, password }, Ct);

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken }, Ct);

    private static async Task<string?> TitleOf(HttpResponseMessage response) =>
        (await response.ReadAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>()).Title;
}
