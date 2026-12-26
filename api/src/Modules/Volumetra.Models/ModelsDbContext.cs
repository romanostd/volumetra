using Microsoft.EntityFrameworkCore;
using Volumetra.Models.Importing;

namespace Volumetra.Models;

/// <summary>Tabelas do módulo, num schema só dele (ADR 0002).</summary>
internal sealed class ModelsDbContext(DbContextOptions<ModelsDbContext> options) : DbContext(options)
{
    public const string Schema = "models";

    public DbSet<Import> Imports => Set<Import>();
    public DbSet<ImportFile> Files => Set<ImportFile>();
    public DbSet<ImportResult> Results => Set<ImportResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Import>(import =>
        {
            import.ToTable("imports");
            import.Property(i => i.Id).ValueGeneratedNever();
            import.Property(i => i.FileName).HasMaxLength(200);
            import.Property(i => i.ContentHash).HasMaxLength(64);
            import.Property(i => i.Schema).HasMaxLength(20);
            import.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            import.Property(i => i.Failure).HasConversion<string>().HasMaxLength(20);
            import.Ignore(i => i.IsOutdated);
            import.Property<uint>("xmin").IsRowVersion();
            // É o banco que garante o reenvio idempotente e um processamento por vez.
            import.HasIndex(i => new { i.VisitorId, i.ContentHash }).IsUnique();
            import.HasIndex(i => i.Status).IsUnique().HasFilter($"\"Status\" = '{nameof(ImportStatus.Processing)}'");
        });

        // O arquivo e o resultado são grandes: em tabelas próprias, consultar o estado não os lê.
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
            // "json", e não "jsonb": guarda os números e a ordem exatamente como foram gerados.
            result.Property(r => r.ElementsJson).HasColumnType("json");
            result.HasOne<Import>().WithOne().HasForeignKey<ImportResult>(r => r.ImportId);
        });
    }
}

/// <summary>IFC em gzip. Existe só até ser lido.</summary>
internal sealed record ImportFile(Guid ImportId, byte[] Gzip);

internal sealed record ImportResult(Guid ImportId, string ElementsJson);
