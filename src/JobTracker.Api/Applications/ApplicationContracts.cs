using System.ComponentModel.DataAnnotations;
using JobTracker.Api.Data;
using JobTracker.Api.Domain;

namespace JobTracker.Api.Applications;

/// <summary>The fields a user can edit. Status is separate because changing it also writes history.</summary>
public record UpdateApplicationRequest
{
    [Required, StringLength(FieldLimits.Company)]
    public required string Company { get; init; }

    [Required, StringLength(FieldLimits.Position)]
    public required string Position { get; init; }

    public required ApplicationType Type { get; init; }

    public required DateOnly AppliedOn { get; init; }

    [StringLength(FieldLimits.Location)]
    public string? Location { get; init; }

    [Url, StringLength(FieldLimits.PostingUrl)]
    public string? PostingUrl { get; init; }

    [StringLength(FieldLimits.Notes)]
    public string? Notes { get; init; }
}

public record CreateApplicationRequest : UpdateApplicationRequest
{
    /// <summary>Can be set when adding an application that is already under way.</summary>
    public ApplicationStatus Status { get; init; } = ApplicationStatus.Applied;
}

public record ChangeStatusRequest
{
    public required ApplicationStatus Status { get; init; }
}

public enum ApplicationSort
{
    Newest,
    Oldest,
    Company
}

public record ApplicationQuery
{
    public ApplicationStatus? Status { get; init; }
    public ApplicationType? Type { get; init; }

    /// <summary>Matches part of the company or position, ignoring case.</summary>
    [StringLength(100)]
    public string? Search { get; init; }

    public DateOnly? AppliedFrom { get; init; }
    public DateOnly? AppliedTo { get; init; }
    public ApplicationSort Sort { get; init; } = ApplicationSort.Newest;

    [Range(1, 100_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

public record ApplicationResponse(
    Guid Id,
    string Company,
    string Position,
    ApplicationType Type,
    ApplicationStatus Status,
    DateOnly AppliedOn,
    string? Location,
    string? PostingUrl,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public record StatusChangeResponse(ApplicationStatus Status, DateTimeOffset ChangedAt);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
