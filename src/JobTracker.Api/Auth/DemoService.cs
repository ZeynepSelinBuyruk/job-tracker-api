using JobTracker.Api.Data;
using JobTracker.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Api.Auth;

/// <summary>
/// Gives every demo visitor an account of their own, so visitors never see or break each
/// other's data. The account has no password, so nobody can sign in to it later.
/// </summary>
public class DemoService(AppDbContext db, UserManager<AppUser> users, TimeProvider clock)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public async Task<Guid> CreateAccountAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();

        // Old demos are cleaned up here, so no background job is needed. Their data goes with them.
        await db.Users.Where(u => u.DemoExpiresAt < now).ExecuteDeleteAsync(ct);

        var email = $"{Guid.NewGuid():N}@demo.invalid";
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            DemoExpiresAt = now + Lifetime
        };

        // Saved together with the user below, or not at all.
        db.JobApplications.AddRange(DemoData.CreateApplications(user.Id, now));
        var result = await users.CreateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Could not create a demo account: {result}");
        }

        return user.Id;
    }
}
