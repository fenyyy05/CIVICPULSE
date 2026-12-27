using CivicPulse.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<IssueCategory> IssueCategories => Set<IssueCategory>();
    public DbSet<Issue> Issues => Set<Issue>();
    public DbSet<IssueStatusHistory> IssueStatusHistories => Set<IssueStatusHistory>();
    public DbSet<IssueVote> IssueVotes => Set<IssueVote>();
    public DbSet<IssueAssignment> IssueAssignments => Set<IssueAssignment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Adjust string lengths for MySQL 5.5 index limit (max 767 bytes)
        builder.Entity<ApplicationUser>(b =>
        {
            b.Property(u => u.Id).HasMaxLength(128);
            b.Property(u => u.NormalizedUserName).HasMaxLength(128);
            b.Property(u => u.NormalizedEmail).HasMaxLength(128);
        });

        builder.Entity<IdentityRole>(b =>
        {
            b.Property(r => r.Id).HasMaxLength(128);
            b.Property(r => r.NormalizedName).HasMaxLength(128);
        });

        builder.Entity<IdentityUserRole<string>>(b =>
        {
            b.Property(r => r.UserId).HasMaxLength(128);
            b.Property(r => r.RoleId).HasMaxLength(128);
        });

        builder.Entity<IdentityUserLogin<string>>(b =>
        {
            b.Property(l => l.LoginProvider).HasMaxLength(128);
            b.Property(l => l.ProviderKey).HasMaxLength(128);
            b.Property(l => l.UserId).HasMaxLength(128);
        });

        builder.Entity<IdentityUserToken<string>>(b =>
        {
            b.Property(t => t.UserId).HasMaxLength(128);
            b.Property(t => t.LoginProvider).HasMaxLength(128);
            b.Property(t => t.Name).HasMaxLength(128);
        });

        // Issue entity configuration
        builder.Entity<Issue>(b =>
        {
            b.HasIndex(i => i.TrackingNumber).IsUnique();
            b.HasIndex(i => i.Status);
            b.HasIndex(i => i.AreaName);
            b.HasIndex(i => i.PriorityScore);
            b.HasIndex(i => i.CreatedAt);

            b.HasOne(i => i.Category)
                .WithMany(c => c.Issues)
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(i => i.Reporter)
                .WithMany(u => u.ReportedIssues)
                .HasForeignKey(i => i.ReporterId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasOne(i => i.AssignedToUser)
                .WithMany(u => u.AssignedIssues)
                .HasForeignKey(i => i.AssignedToUserId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasOne(i => i.DuplicateOfIssue)
                .WithMany()
                .HasForeignKey(i => i.DuplicateOfIssueId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // IssueStatusHistory
        builder.Entity<IssueStatusHistory>(b =>
        {
            b.HasOne(h => h.Issue)
                .WithMany(i => i.StatusHistories)
                .HasForeignKey(h => h.IssueId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(h => h.ChangedByUser)
                .WithMany(u => u.StatusChanges)
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // IssueVote
        builder.Entity<IssueVote>(b =>
        {
            b.HasIndex(v => new { v.IssueId, v.UserId });

            b.HasOne(v => v.Issue)
                .WithMany(i => i.Votes)
                .HasForeignKey(v => v.IssueId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(v => v.User)
                .WithMany(u => u.Votes)
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // IssueAssignment
        builder.Entity<IssueAssignment>(b =>
        {
            b.HasOne(a => a.Issue)
                .WithMany(i => i.Assignments)
                .HasForeignKey(a => a.IssueId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(a => a.AssignedToUser)
                .WithMany()
                .HasForeignKey(a => a.AssignedToUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
