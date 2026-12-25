using JobTracker.Api.Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<StatusChange> StatusChanges => Set<StatusChange>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<JobApplication>(entity =>
        {
            entity.Property(a => a.Company).HasMaxLength(FieldLimits.Company);
            entity.Property(a => a.Position).HasMaxLength(FieldLimits.Position);
            entity.Property(a => a.Location).HasMaxLength(FieldLimits.Location);
            entity.Property(a => a.PostingUrl).HasMaxLength(FieldLimits.PostingUrl);
            entity.Property(a => a.Notes).HasMaxLength(FieldLimits.Notes);

            // Stored as text so the rows are readable and reordering the enum cannot corrupt data.
            entity.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(a => a.Type).HasConversion<string>().HasMaxLength(20);

            // Every query starts from "this user's applications".
            entity.HasIndex(a => new { a.UserId, a.Status });
            entity.HasIndex(a => new { a.UserId, a.AppliedOn });

            entity.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
            entity.HasMany(a => a.StatusHistory).WithOne().HasForeignKey(c => c.JobApplicationId);
        });

        builder.Entity<StatusChange>()
            .Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

        builder.Entity<RefreshToken>(entity =>
        {
            entity.Property(t => t.TokenHash).HasMaxLength(64);
            entity.HasIndex(t => t.TokenHash).IsUnique();
            entity.HasOne<AppUser>().WithMany().HasForeignKey(t => t.UserId);
        });
    }
}
