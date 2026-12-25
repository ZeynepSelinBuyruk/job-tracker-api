using System.Net.Http.Json;
using JobTracker.Api.Domain;
using JobTracker.Api.Statistics;

namespace JobTracker.Api.Tests;

public class StatisticsTests(ApiFactory factory)
{
    [Fact]
    public async Task New_user_gets_zeros()
    {
        var client = await factory.CreateSignedInClientAsync();

        var statistics = await client.GetAsync<StatisticsResponse>("/api/statistics");

        Assert.Equal(0, statistics.Total);
        Assert.Equal(0, statistics.ResponseRate);
        Assert.Equal(4, statistics.ByStatus.Count);
        Assert.Empty(statistics.ByMonth);
    }

    [Fact]
    public async Task Rejection_after_an_interview_still_counts_as_an_interview()
    {
        var client = await factory.CreateSignedInClientAsync();
        var otherUser = await factory.CreateSignedInClientAsync();
        await otherUser.AddApplicationAsync();

        await client.AddApplicationAsync(appliedOn: "2026-01-05");
        await client.AddApplicationAsync(appliedOn: "2026-01-20");
        await client.AddApplicationAsync(appliedOn: "2026-02-01", status: "Rejected");
        var interviewed = await client.AddApplicationAsync(appliedOn: "2026-02-02", status: "Interview");
        await client.PatchAsJsonAsync($"/api/applications/{interviewed.Id}/status",
            new { status = "Rejected" }, TestContext.Current.CancellationToken);

        var statistics = await client.GetAsync<StatisticsResponse>("/api/statistics");

        Assert.Equal(4, statistics.Total);
        Assert.Equal(2, statistics.ByStatus[ApplicationStatus.Rejected]);
        Assert.Equal(0.5, statistics.ResponseRate);
        Assert.Equal(0.25, statistics.InterviewRate);
        Assert.Equal([new MonthlyCount(2026, 1, 2), new MonthlyCount(2026, 2, 2)], statistics.ByMonth);
    }
}
