using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace JobTracker.Api.Auth;

public static class CurrentUser
{
    /// <summary>Reads the user id from the validated access token.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("The access token has no subject."));
}
