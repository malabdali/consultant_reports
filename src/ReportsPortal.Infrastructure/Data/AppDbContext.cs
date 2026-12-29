using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ReportsPortal.Core.Entities;

namespace ReportsPortal.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Title> Titles => Set<Title>();
    public DbSet<TitleShare> TitleShares => Set<TitleShare>();
    public DbSet<FileVersion> FileVersions => Set<FileVersion>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AllowedHost> AllowedHosts => Set<AllowedHost>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Prefix every Identity table; never touch pre-existing tables in the shared database.
        builder.Entity<ApplicationUser>(e =>
        {
            e.ToTable("rp_users");
            e.Property(u => u.FullName).HasMaxLength(200);
        });
        builder.Entity<IdentityRole>(e => e.ToTable("rp_roles"));
        builder.Entity<IdentityUserRole<string>>(e => e.ToTable("rp_user_roles"));
        builder.Entity<IdentityUserClaim<string>>(e => e.ToTable("rp_user_claims"));
        builder.Entity<IdentityUserLogin<string>>(e => e.ToTable("rp_user_logins"));
        builder.Entity<IdentityRoleClaim<string>>(e => e.ToTable("rp_role_claims"));
        builder.Entity<IdentityUserToken<string>>(e => e.ToTable("rp_user_tokens"));

        builder.Entity<Category>(e =>
        {
            e.ToTable("rp_categories");
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<Title>(e =>
        {
            e.ToTable("rp_titles");
            e.Property(t => t.Name).HasMaxLength(200).IsRequired();
            e.Property(t => t.Description).HasMaxLength(2000);
            e.Property(t => t.Url).HasMaxLength(2048);
            e.Property(t => t.IframeCheckDetail).HasMaxLength(500);
            e.Property(t => t.BannerFileName).HasMaxLength(300);
            e.HasOne(t => t.Owner).WithMany(u => u.OwnedTitles)
                .HasForeignKey(t => t.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.Category).WithMany(c => c.Titles)
                .HasForeignKey(t => t.CategoryId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(t => t.OwnerId);
            e.HasIndex(t => t.CategoryId);
        });

        builder.Entity<TitleShare>(e =>
        {
            e.ToTable("rp_title_shares");
            e.HasKey(s => new { s.TitleId, s.UserId });
            e.HasOne(s => s.Title).WithMany(t => t.Shares)
                .HasForeignKey(s => s.TitleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.User).WithMany()
                .HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FileVersion>(e =>
        {
            e.ToTable("rp_file_versions");
            e.Property(f => f.StoredFileName).HasMaxLength(100).IsRequired();
            e.Property(f => f.OriginalFileName).HasMaxLength(260).IsRequired();
            e.Property(f => f.ContentType).HasMaxLength(100).IsRequired();
            e.HasOne(f => f.Title).WithMany(t => t.FileVersions)
                .HasForeignKey(f => f.TitleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.UploadedBy).WithMany()
                .HasForeignKey(f => f.UploadedById).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(f => new { f.TitleId, f.IsCurrent });
        });

        builder.Entity<AuditLog>(e =>
        {
            e.ToTable("rp_audit_logs");
            e.Property(a => a.UserName).HasMaxLength(256);
            e.Property(a => a.Action).HasMaxLength(50).IsRequired();
            e.Property(a => a.EntityType).HasMaxLength(50);
            e.Property(a => a.EntityId).HasMaxLength(50);
            e.Property(a => a.Details).HasMaxLength(2000);
            e.Property(a => a.IpAddress).HasMaxLength(45);
            e.HasIndex(a => a.CreatedAt);
        });

        builder.Entity<AllowedHost>(e =>
        {
            e.ToTable("rp_host_allowlist");
            e.Property(h => h.Host).HasMaxLength(255).IsRequired();
            e.HasIndex(h => h.Host).IsUnique();
        });
    }
}
