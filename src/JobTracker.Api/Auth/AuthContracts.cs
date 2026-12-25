using System.ComponentModel.DataAnnotations;

namespace JobTracker.Api.Auth;

public record RegisterRequest
{
    [EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }
}

public record LoginRequest
{
    [StringLength(254)]
    public required string Email { get; init; }

    [StringLength(128)]
    public required string Password { get; init; }
}

public record RefreshRequest
{
    [StringLength(200)]
    public required string RefreshToken { get; init; }
}

public record TokenResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken);
