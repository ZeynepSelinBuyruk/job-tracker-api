namespace JobTracker.Api.Domain;

/// <summary>
/// Lets a client get a new access token without asking for the password again.
/// Each one works once, and only its hash is stored, so a leaked database does not leak sessions.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid UserId { get; init; }
    public required string TokenHash { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? RevokedAt { get; set; }
}
