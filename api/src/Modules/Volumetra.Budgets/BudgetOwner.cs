namespace Volumetra.Budgets;

internal enum OwnerKind
{
    Import,

    Project,
}

internal sealed record BudgetOwner(OwnerKind Kind, Guid Id);
