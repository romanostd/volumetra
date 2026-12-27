using Microsoft.EntityFrameworkCore;

namespace Volumetra.Costs;

internal sealed class CostsDbContext(DbContextOptions<CostsDbContext> options) : DbContext(options)
{
    public const string Schema = "costs";

    public DbSet<UploadedReference> References => Set<UploadedReference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<UploadedReference>(reference =>
        {
            reference.ToTable("references");
            reference.HasKey(r => new { r.VisitorId, r.ReferenceId });
            reference.Property(r => r.ReferenceId).HasMaxLength(100);
            reference.HasIndex(r => r.ExpiresAt);
        });
    }
}

internal sealed record UploadedReference(
    Guid VisitorId, string ReferenceId, byte[] Content, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);
