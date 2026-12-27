using Microsoft.EntityFrameworkCore;

namespace Volumetra.Costs;

internal sealed class CostsDbContext(DbContextOptions<CostsDbContext> options) : DbContext(options)
{
    public const string Schema = "costs";

    public DbSet<UploadedReference> References => Set<UploadedReference>();
    public DbSet<StoredSinapiMonth> SinapiMonths => Set<StoredSinapiMonth>();
    public DbSet<StoredSinapiPrices> SinapiPrices => Set<StoredSinapiPrices>();
    public DbSet<StoredSinapiCheck> SinapiChecks => Set<StoredSinapiCheck>();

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
        modelBuilder.Entity<StoredSinapiMonth>(month =>
        {
            month.ToTable("sinapi_months");
            month.HasKey(m => m.Month);
            month.Property(m => m.Month).HasMaxLength(7);
            month.Property(m => m.Issued).HasMaxLength(20);
        });
        modelBuilder.Entity<StoredSinapiPrices>(prices =>
        {
            prices.ToTable("sinapi_prices");
            prices.HasKey(p => p.ReferenceId);
            prices.Property(p => p.ReferenceId).HasMaxLength(100);
            prices.Property(p => p.State).HasMaxLength(2);
            prices.Property(p => p.Basis).HasConversion<string>().HasMaxLength(20);
            prices.HasOne<StoredSinapiMonth>().WithMany().HasForeignKey(p => p.Month);
        });
        modelBuilder.Entity<StoredSinapiCheck>(check =>
        {
            check.ToTable("sinapi_checks");
            check.Property(c => c.Id).ValueGeneratedNever();
        });
    }
}

internal sealed record UploadedReference(
    Guid VisitorId, string ReferenceId, byte[] Content, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

internal sealed record StoredSinapiMonth(string Month, string? Issued, byte[] Catalogue, DateTimeOffset ImportedAt);

internal sealed record StoredSinapiPrices(
    string ReferenceId, string Month, string State, SinapiBasis Basis, byte[] Costs);

internal sealed record StoredSinapiCheck(int Id, DateTimeOffset At);
