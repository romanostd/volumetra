import { HttpResourceRef, httpResource } from '@angular/common/http';
import { DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, finalize } from 'rxjs';
import { Budget, BudgetChoice, BudgetItem, CostReference } from './budget';
import { BudgetOwner, BudgetsApi } from './budgets-api';

export class BudgetEditor {
  readonly budget: HttpResourceRef<Budget | undefined>;
  readonly references: HttpResourceRef<CostReference[] | undefined>;
  readonly current = computed(() => (this.budget.hasValue() ? this.budget.value() : undefined));
  readonly saving = signal(false);
  readonly saveFailed = signal(false);

  private readonly api = inject(BudgetsApi);
  private readonly destroyed = inject(DestroyRef);

  constructor(private readonly owner: () => BudgetOwner | undefined) {
    this.budget = httpResource<Budget>(() => {
      const current = owner();
      return current && this.api.budget(current);
    });
    this.references = httpResource<CostReference[]>(() =>
      owner() ? this.api.references() : undefined,
    );
  }

  add(choice: BudgetChoice): void {
    this.save((owner) => this.api.setItem(owner, choice));
  }

  remove(item: BudgetItem): void {
    this.save((owner) => this.api.removeItem(owner, item));
  }

  changeReference(reference: string): void {
    this.save((owner) => this.api.setReference(owner, reference));
  }

  useNewReference(reference: string): void {
    this.references.reload();
    this.changeReference(reference);
  }

  private save(change: (owner: BudgetOwner) => Observable<Budget>): void {
    const owner = this.owner();
    if (!owner) return;
    this.saving.set(true);
    this.saveFailed.set(false);
    change(owner)
      .pipe(
        takeUntilDestroyed(this.destroyed),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (budget) => this.budget.set(budget),
        error: () => this.saveFailed.set(true),
      });
  }
}
