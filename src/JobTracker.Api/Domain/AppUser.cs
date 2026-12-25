using Microsoft.AspNetCore.Identity;

namespace JobTracker.Api.Domain;

/// <summary>Identity supplies the e-mail, password hash and lockout fields.</summary>
public class AppUser : IdentityUser<Guid>;
