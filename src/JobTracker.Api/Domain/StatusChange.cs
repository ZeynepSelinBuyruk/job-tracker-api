namespace JobTracker.Api.Domain;

/// <summary>One step in an application's history: the status it moved to, and when.</summary>
public class StatusChange
{
    public long Id { get; init; }
    public Guid JobApplicationId { get; init; }
    public required ApplicationStatus Status { get; init; }
    public required DateTimeOffset ChangedAt { get; init; }
}
