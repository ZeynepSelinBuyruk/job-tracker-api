using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using JobTracker.Api.Data;
using JobTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace JobTracker.Api.Auth;

public class TokenService(
    AppDbContext db,
    IOptions<JwtOptions> options,
    TimeProvider clock,
    ILogger<TokenService> logger)
{
    private readonly JwtOptions _jwt = options.Value;

    /// <summary>Creates a short-lived access token and a single-use refresh token.</summary>
    public async Task<TokenResponse> IssueAsync(Guid userId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var expiresAt = now.AddMinutes(_jwt.AccessTokenMinutes);

        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())]),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(_jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
        });

        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(refreshToken),
            ExpiresAt = now.AddDays(_jwt.RefreshTokenDays)
        });
        await db.SaveChangesAsync(ct);

        return new TokenResponse(accessToken, expiresAt, refreshToken);
    }

    /// <summary>Swaps a refresh token for a new pair. Returns null when the token is not usable.</summary>
    public async Task<TokenResponse?> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null || stored.ExpiresAt <= clock.GetUtcNow())
        {
            return null;
        }

        // The database decides who wins if the same token arrives twice at the same moment.
        if (!await RevokeAsync(refreshToken, ct))
        {
            // A used token came back, so someone may have copied it. End every session of this user.
            logger.LogWarning("Refresh token reuse detected for user {UserId}", stored.UserId);
            await RevokeActiveAsync(db.RefreshTokens.Where(t => t.UserId == stored.UserId), ct);
            return null;
        }

        return await IssueAsync(stored.UserId, ct);
    }

    /// <summary>Revokes one refresh token. Returns false if it was unknown or already revoked.</summary>
    public async Task<bool> RevokeAsync(string refreshToken, CancellationToken ct)
    {
        var hash = Hash(refreshToken);
        return await RevokeActiveAsync(db.RefreshTokens.Where(t => t.TokenHash == hash), ct) == 1;
    }

    private Task<int> RevokeActiveAsync(IQueryable<RefreshToken> tokens, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return tokens
            .Where(t => t.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.RevokedAt, now), ct);
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
