namespace JobTracker.Api.Domain;

public class JobApplication
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid UserId { get; init; }

    public required string Company { get; set; }
    public required string Position { get; set; }
    public required ApplicationType Type { get; set; }
    public required DateOnly AppliedOn { get; set; }
    public string? Location { get; set; }
    public string? PostingUrl { get; set; }
    public string? Notes { get; set; }

    /// <summary>Changed only through <see cref="ChangeStatus"/>, so the history never misses a step.</summary>
    public ApplicationStatus Status { get; private set; }

    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }

    public List<StatusChange> StatusHistory { get; } = [];

    public void ChangeStatus(ApplicationStatus newStatus, DateTimeOffset now)
    {
        var isFirstStatus = StatusHistory.Count == 0;
        if (!isFirstStatus && newStatus == Status)
        {
            return;
        }

        Status = newStatus;
        UpdatedAt = now;
        StatusHistory.Add(new StatusChange { Status = newStatus, ChangedAt = now });
    }
}
