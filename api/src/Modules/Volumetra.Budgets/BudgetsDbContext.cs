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
            budget.ToTable("budgets", table => table.HasCheckConstraint(
                "CK_budgets_owner", """num_nonnulls("ImportId", "ProjectId") = 1"""));
            budget.Property(b => b.Id).ValueGeneratedNever();
            budget.Property(b => b.Reference).HasMaxLength(100);
            budget.HasIndex(b => b.ImportId).IsUnique();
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
    }
}

internal sealed record SavedBudget(Guid Id, Guid? ImportId, Guid? ProjectId, string Reference);

internal sealed record SavedItem(
    Guid BudgetId, string Model, string Line, string Composition, string Measure, decimal Factor)
{
    public int Order { get; private set; }
}
