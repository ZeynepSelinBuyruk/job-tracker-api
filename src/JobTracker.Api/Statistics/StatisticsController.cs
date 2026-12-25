using JobTracker.Api.Auth;
using JobTracker.Api.Data;
using JobTracker.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Api.Statistics;

/// <param name="ResponseRate">Share of applications that got any answer, from 0 to 1.</param>
/// <param name="InterviewRate">Share that reached an interview, even if later rejected, from 0 to 1.</param>
public record StatisticsResponse(
    int Total,
    IReadOnlyDictionary<ApplicationStatus, int> ByStatus,
    double ResponseRate,
    double InterviewRate,
    IReadOnlyList<MonthlyCount> ByMonth);

public record MonthlyCount(int Year, int Month, int Count);

[ApiController]
[Route("api/statistics")]
public class StatisticsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<StatisticsResponse> Get(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var applications = db.JobApplications.Where(a => a.UserId == userId);

        var counts = await applications
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Count, ct);

        // The current status is not enough here: a rejection may have come after an interview.
        var interviewed = await applications.CountAsync(
            a => a.StatusHistory.Any(c => c.Status == ApplicationStatus.Interview), ct);

        var byMonth = await applications
            .GroupBy(a => new { a.AppliedOn.Year, a.AppliedOn.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new MonthlyCount(g.Key.Year, g.Key.Month, g.Count()))
            .ToListAsync(ct);

        var total = counts.Values.Sum();
        var answered = total - counts.GetValueOrDefault(ApplicationStatus.Applied);

        return new StatisticsResponse(
            total,
            Enum.GetValues<ApplicationStatus>().ToDictionary(s => s, s => counts.GetValueOrDefault(s)),
            Rate(answered, total),
            Rate(interviewed, total),
            byMonth);
    }

    private static double Rate(int part, int total) =>
        total == 0 ? 0 : Math.Round((double)part / total, 3);
}
