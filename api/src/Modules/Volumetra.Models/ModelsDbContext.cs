using Microsoft.EntityFrameworkCore;
using Volumetra.Models.Importing;
using Volumetra.Models.Projects;

namespace Volumetra.Models;

internal sealed class ModelsDbContext(DbContextOptions<ModelsDbContext> options) : DbContext(options)
{
    public const string Schema = "models";

    public DbSet<Import> Imports => Set<Import>();
    public DbSet<ImportFile> Files => Set<ImportFile>();
    public DbSet<ImportResult> Results => Set<ImportResult>();
    public DbSet<Project> Projects => Set<Project>();

    public IQueryable<Import> VisibleTo(Guid visitor, DateTimeOffset now) =>
        Imports.AsNoTracking().Where(import => import.VisitorId == visitor && import.ExpiresAt > now);

    public async Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellation)
    {
        await Projects.Where(project => project.ExpiresAt <= now).ExecuteDeleteAsync(cancellation);
        await Imports.Where(import => import.ExpiresAt <= now).ExecuteDeleteAsync(cancellation);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Import>(import =>
        {
            import.ToTable("imports");
            import.Property(i => i.Id).ValueGeneratedNever();
            import.Property(i => i.FileName).HasMaxLength(200);
            import.Property(i => i.ContentHash).HasMaxLength(64);
            import.Property(i => i.NetworkHash).HasMaxLength(NetworkPseudonym.Length);
            import.Property(i => i.TraceParent).HasMaxLength(55);
            import.Property(i => i.Schema).HasMaxLength(20);
            import.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            import.Property(i => i.Failure).HasConversion<string>().HasMaxLength(20);
            import.Ignore(i => i.IsOutdated);
            import.Property<uint>("xmin").IsRowVersion();
            import.HasIndex(i => new { i.VisitorId, i.ContentHash }).IsUnique();
            import.HasIndex(i => i.Status).IsUnique().HasFilter($"\"Status\" = '{nameof(ImportStatus.Processing)}'");
        });

        modelBuilder.Entity<ImportFile>(file =>
        {
            file.ToTable("import_files");
            file.HasKey(f => f.ImportId);
            file.HasOne<Import>().WithOne().HasForeignKey<ImportFile>(f => f.ImportId);
        });
        modelBuilder.Entity<ImportResult>(result =>
        {
            result.ToTable("import_results");
            result.HasKey(r => r.ImportId);
            result.Property(r => r.ElementsJson).HasColumnType("json");
            result.HasOne<Import>().WithOne().HasForeignKey<ImportResult>(r => r.ImportId);
        });
        modelBuilder.Entity<Project>(project =>
        {
            project.ToTable("projects");
            project.Property(p => p.Id).ValueGeneratedNever();
            project.Property(p => p.Name).HasMaxLength(Project.MaxNameLength);
            project.HasIndex(p => p.VisitorId);
        });
    }
}

internal sealed record ImportFile(Guid ImportId, byte[] Gzip);

internal sealed record ImportResult(Guid ImportId, string ElementsJson);
