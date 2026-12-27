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
    public DbSet<Upload> Uploads => Set<Upload>();

    public IQueryable<Import> VisibleTo(Guid visitor, DateTimeOffset now) =>
        Imports.AsNoTracking().Where(import => import.VisitorId == visitor && import.ExpiresAt > now);

    public async Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellation)
    {
        await Projects.Where(project => project.ExpiresAt <= now).ExecuteDeleteAsync(cancellation);
        await Imports.Where(import => import.ExpiresAt <= now).ExecuteDeleteAsync(cancellation);
        await Uploads.Where(upload => upload.CountsUntil <= now).ExecuteDeleteAsync(cancellation);
    }

    public async Task<DateTimeOffset?> NextExpiryAsync(CancellationToken cancellation)
    {
        var import = await Imports.MinAsync(import => (DateTimeOffset?)import.ExpiresAt, cancellation);
        var upload = await Uploads.MinAsync(upload => (DateTimeOffset?)upload.CountsUntil, cancellation);
        return import < upload || upload is null ? import : upload;
    }

    public Task<long> StoredBytesAsync(CancellationToken cancellation) =>
        Database.SqlQuery<long>(
            $"""SELECT coalesce(sum(pg_column_size("ElementsJson")), 0)::bigint AS "Value" FROM models.import_results""")
            .SingleAsync(cancellation);

    public Task LockVisitorAsync(Guid visitor, CancellationToken cancellation) =>
        Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({visitor.ToString()}, 0))", cancellation);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Import>(import =>
        {
            import.ToTable("imports");
            import.Property(i => i.Id).ValueGeneratedNever();
            import.Property(i => i.FileName).HasMaxLength(200);
            import.Property(i => i.ContentHash).HasMaxLength(64);
            import.Property(i => i.TraceParent).HasMaxLength(55);
            import.Property(i => i.Schema).HasMaxLength(20);
            import.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            import.Property(i => i.Failure).HasConversion<string>().HasMaxLength(20);
            import.Ignore(i => i.IsOutdated);
            import.Property<uint>("xmin").IsRowVersion();
            import.HasIndex(i => new { i.VisitorId, i.ContentHash }).IsUnique();
            import.HasIndex(i => i.Status).IsUnique().HasFilter($"\"Status\" = '{nameof(ImportStatus.Processing)}'");
        });

        modelBuilder.Entity<Upload>(upload =>
        {
            upload.ToTable("uploads");
            upload.Property(u => u.Id).ValueGeneratedNever();
            upload.Property(u => u.NetworkHash).HasMaxLength(NetworkPseudonym.Length);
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
