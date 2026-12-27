using Microsoft.EntityFrameworkCore;

namespace Volumetra.Budgets;

internal sealed class BudgetsDbContext(DbContextOptions<BudgetsDbContext> options) : DbContext(options)
{
    public const string Schema = "budgets";

    public DbSet<SavedBudget> Budgets => Set<SavedBudget>();
    public DbSet<SavedItem> Items => Set<SavedItem>();
    public DbSet<Dismissal> Dismissals => Set<Dismissal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<SavedBudget>(budget =>
        {
            budget.ToTable("budgets");
            budget.Property(b => b.Id).ValueGeneratedNever();
            budget.Property(b => b.Reference).HasMaxLength(100);
            budget.HasIndex(b => b.ProjectId).IsUnique();
        });
        modelBuilder.Entity<SavedItem>(item =>
        {
            item.ToTable("items");
            item.HasKey(i => new { i.BudgetId, i.Model, i.Line, i.Composition });
            item.Property(i => i.Model).HasMaxLength(50);
            item.Property(i => i.Composition).HasMaxLength(50);
            item.Property(i => i.Measure).HasMaxLength(100);
            item.Property(i => i.Factor).HasPrecision(9, 4);
            item.Property(i => i.Order).UseIdentityAlwaysColumn();
            item.HasOne<SavedBudget>().WithMany().HasForeignKey(i => i.BudgetId);
        });
        modelBuilder.Entity<Dismissal>(dismissal =>
        {
            dismissal.ToTable("dismissals");
            dismissal.HasKey(d => new { d.BudgetId, d.Model, d.Line, d.Composition });
            dismissal.Property(d => d.Model).HasMaxLength(50);
            dismissal.Property(d => d.Composition).HasMaxLength(50);
            dismissal.HasOne<SavedBudget>().WithMany().HasForeignKey(d => d.BudgetId);
        });
    }
}

internal sealed record SavedBudget(Guid Id, Guid ProjectId, string Reference);

internal sealed record Dismissal(Guid BudgetId, string Model, string Line, string Composition);

internal sealed record SavedItem(
    Guid BudgetId, string Model, string Line, string Composition, string Measure, decimal Factor)
{
    public int Order { get; private set; }
}
