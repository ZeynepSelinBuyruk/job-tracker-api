using Microsoft.AspNetCore.Identity;

namespace JobTracker.Api.Domain;

/// <summary>Identity supplies the e-mail, password hash and lockout fields.</summary>
public class AppUser : IdentityUser<Guid>
{
    /// <summary>Set only on the temporary accounts behind "Try the demo". They are deleted after this time.</summary>
    public DateTimeOffset? DemoExpiresAt { get; init; }
}
