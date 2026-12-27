using Microsoft.EntityFrameworkCore;

namespace Volumetra.Budgets;

internal sealed class BudgetsDbContext(DbContextOptions<BudgetsDbContext> options) : DbContext(options)
{
    public const string Schema = "budgets";

    public DbSet<SavedBudget> Budgets => Set<SavedBudget>();
    public DbSet<SavedItem> Items => Set<SavedItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<SavedBudget>(budget =>
        {
            budget.ToTable("budgets");
            budget.HasKey(b => b.ImportId);
            budget.Property(b => b.ImportId).ValueGeneratedNever();
            budget.Property(b => b.Reference).HasMaxLength(100);
        });
        modelBuilder.Entity<SavedItem>(item =>
        {
            item.ToTable("items");
            item.HasKey(i => new { i.ImportId, i.Line, i.Composition });
            item.Property(i => i.Composition).HasMaxLength(50);
            item.Property(i => i.Measure).HasMaxLength(100);
            item.Property(i => i.Factor).HasPrecision(9, 4);
            item.Property(i => i.Order).UseIdentityAlwaysColumn();
            item.HasOne<SavedBudget>().WithMany().HasForeignKey(i => i.ImportId);
        });
    }
}

internal sealed record SavedBudget(Guid ImportId, string Reference);

internal sealed record SavedItem(Guid ImportId, string Line, string Composition, string Measure, decimal Factor)
{
    public int Order { get; private set; }
}
