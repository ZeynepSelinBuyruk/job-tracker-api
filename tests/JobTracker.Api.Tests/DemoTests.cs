using System.Net;
using System.Net.Http.Json;
using JobTracker.Api.Applications;
using JobTracker.Api.Auth;
using JobTracker.Api.Data;
using JobTracker.Api.Statistics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JobTracker.Api.Tests;

public class DemoTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Demo_starts_with_sample_data_that_covers_every_status()
    {
        var (client, _) = await StartDemoAsync();

        var statistics = await client.GetAsync<StatisticsResponse>("/api/statistics");

        Assert.All(statistics.ByStatus.Values, count => Assert.NotEqual(0, count));
        Assert.True(statistics.ByMonth.Count > 1);
    }

    [Fact]
    public async Task Demo_visitors_do_not_share_data()
    {
        var (first, _) = await StartDemoAsync();
        var (second, _) = await StartDemoAsync();
        var application = await first.AddApplicationAsync("Only mine");

        var response = await second.GetAsync($"/api/applications/{application.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Starting_a_demo_deletes_expired_ones_and_nothing_else()
    {
        var realUser = await factory.CreateSignedInClientAsync();
        await realUser.AddApplicationAsync();
        var (expired, expiredTokens) = await StartDemoAsync();
        var (active, _) = await StartDemoAsync();
        await ExpireAsync(expired);

        await StartDemoAsync();

        var refresh = await expired.PostAsJsonAsync("/api/auth/refresh", new { expiredTokens.RefreshToken }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        Assert.Equal(0, await CountAsync(expired));
        Assert.NotEqual(0, await CountAsync(active));
        Assert.Equal(1, await CountAsync(realUser));
    }

    private async Task<(HttpClient Client, TokenResponse Tokens)> StartDemoAsync()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsync("/api/auth/demo", null, Ct);
        response.EnsureSuccessStatusCode();
        var tokens = await response.ReadAsync<TokenResponse>();
        client.UseToken(tokens.AccessToken);
        return (client, tokens);
    }

    private static async Task<int> CountAsync(HttpClient client) =>
        (await client.GetAsync<PagedResponse<ApplicationResponse>>("/api/applications")).TotalCount;

    /// <summary>Moves the demo's end into the past, as if a day had gone by.</summary>
    private async Task ExpireAsync(HttpClient client)
    {
        var application = await client.AddApplicationAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Users
            .Where(u => db.JobApplications.Any(a => a.Id == application.Id && a.UserId == u.Id))
            .ExecuteUpdateAsync(
                update => update.SetProperty(u => u.DemoExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);
    }
}
