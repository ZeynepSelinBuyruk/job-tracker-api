using System.Linq.Expressions;
using JobTracker.Api.Data;
using JobTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Api.Applications;

/// <summary>
/// Every method takes the user id and filters by it. Someone else's application therefore looks
/// exactly like one that does not exist.
/// </summary>
public class ApplicationService(AppDbContext db, TimeProvider clock)
{
    private static readonly Expression<Func<JobApplication, ApplicationResponse>> ToResponse = a =>
        new ApplicationResponse(a.Id, a.Company, a.Position, a.Type, a.Status, a.AppliedOn,
            a.Location, a.PostingUrl, a.Notes, a.CreatedAt, a.UpdatedAt);

    private static readonly Func<JobApplication, ApplicationResponse> MapToResponse = ToResponse.Compile();

    public async Task<PagedResponse<ApplicationResponse>> ListAsync(
        Guid userId, ApplicationQuery query, CancellationToken ct)
    {
        var applications = OwnedBy(userId);

        if (query.Status is { } status)
        {
            applications = applications.Where(a => a.Status == status);
        }

        if (query.Type is { } type)
        {
            applications = applications.Where(a => a.Type == type);
        }

        if (query.AppliedFrom is { } from)
        {
            applications = applications.Where(a => a.AppliedOn >= from);
        }

        if (query.AppliedTo is { } to)
        {
            applications = applications.Where(a => a.AppliedOn <= to);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search.Trim())}%";
            applications = applications.Where(a =>
                EF.Functions.ILike(a.Company, pattern, @"\") || EF.Functions.ILike(a.Position, pattern, @"\"));
        }

        var totalCount = await applications.CountAsync(ct);

        // Id is the tie-breaker: without it, rows with equal values could repeat or vanish between pages.
        var sorted = query.Sort switch
        {
            ApplicationSort.Oldest => applications.OrderBy(a => a.AppliedOn).ThenBy(a => a.Id),
            ApplicationSort.Company => applications.OrderBy(a => a.Company).ThenBy(a => a.Id),
            _ => applications.OrderByDescending(a => a.AppliedOn).ThenByDescending(a => a.Id)
        };

        var items = await sorted
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ToResponse)
            .ToListAsync(ct);

        return new PagedResponse<ApplicationResponse>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<ApplicationResponse?> GetAsync(Guid userId, Guid id, CancellationToken ct) =>
        OwnedBy(userId).Where(a => a.Id == id).Select(ToResponse).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<StatusChangeResponse>?> GetHistoryAsync(
        Guid userId, Guid id, CancellationToken ct) =>
        await OwnedBy(userId)
            .Where(a => a.Id == id)
            .Select(a => a.StatusHistory
                .OrderBy(c => c.Id)
                .Select(c => new StatusChangeResponse(c.Status, c.ChangedAt))
                .ToList())
            .SingleOrDefaultAsync(ct);

    public async Task<ApplicationResponse> CreateAsync(
        Guid userId, CreateApplicationRequest request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var application = new JobApplication
        {
            UserId = userId,
            Company = request.Company.Trim(),
            Position = request.Position.Trim(),
            Type = request.Type,
            AppliedOn = request.AppliedOn,
            Location = request.Location,
            PostingUrl = request.PostingUrl,
            Notes = request.Notes,
            CreatedAt = now
        };
        application.ChangeStatus(request.Status, now);

        db.JobApplications.Add(application);
        await db.SaveChangesAsync(ct);
        return MapToResponse(application);
    }

    public async Task<ApplicationResponse?> UpdateAsync(
        Guid userId, Guid id, UpdateApplicationRequest request, CancellationToken ct)
    {
        var application = await db.JobApplications
            .SingleOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);
        if (application is null)
        {
            return null;
        }

        application.Company = request.Company.Trim();
        application.Position = request.Position.Trim();
        application.Type = request.Type;
        application.AppliedOn = request.AppliedOn;
        application.Location = request.Location;
        application.PostingUrl = request.PostingUrl;
        application.Notes = request.Notes;
        application.UpdatedAt = clock.GetUtcNow();

        await db.SaveChangesAsync(ct);
        return MapToResponse(application);
    }

    public async Task<ApplicationResponse?> ChangeStatusAsync(
        Guid userId, Guid id, ApplicationStatus status, CancellationToken ct)
    {
        var application = await db.JobApplications
            .Include(a => a.StatusHistory)
            .SingleOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);
        if (application is null)
        {
            return null;
        }

        application.ChangeStatus(status, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return MapToResponse(application);
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken ct) =>
        await OwnedBy(userId).Where(a => a.Id == id).ExecuteDeleteAsync(ct) == 1;

    private IQueryable<JobApplication> OwnedBy(Guid userId) =>
        db.JobApplications.AsNoTracking().Where(a => a.UserId == userId);

    // In LIKE, % and _ are wildcards. Escaping them makes a search for "100%" mean exactly that.
    private static string EscapeLike(string text) =>
        text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
