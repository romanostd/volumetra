import { HttpErrorResponse, HttpResourceRef, httpResource } from '@angular/common/http';
import { DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, finalize } from 'rxjs';
import { Budget, BudgetChoice, BudgetItem, CostReference } from './budget';
import { BudgetsApi } from './budgets-api';

export class BudgetEditor {
  readonly budget: HttpResourceRef<Budget | undefined>;
  readonly references: HttpResourceRef<CostReference[] | undefined>;
  readonly current = computed(() => (this.budget.hasValue() ? this.budget.value() : undefined));
  readonly pricesAreGone = computed(() => isPricesGone(this.budget.error()));
  readonly saving = signal(false);
  readonly saveFailed = signal(false);

  private readonly api = inject(BudgetsApi);
  private readonly destroyed = inject(DestroyRef);

  constructor(private readonly project: () => string | undefined) {
    this.budget = httpResource<Budget>(() => {
      const current = project();
      return current ? this.api.budget(current) : undefined;
    });
    this.references = httpResource<CostReference[]>(() =>
      project() ? this.api.references() : undefined,
    );
  }

  add(choice: BudgetChoice): void {
    this.save((project) => this.api.setItem(project, choice));
  }

  remove(item: BudgetItem): void {
    this.save((project) => this.api.removeItem(project, item));
  }

  confirmSuggestions(): void {
    this.save((project) => this.api.confirmSuggestions(project));
  }

  changeReference(reference: string): void {
    this.save((project) => this.api.setReference(project, reference));
  }

  useNewReference(reference: string): void {
    this.references.reload();
    this.changeReference(reference);
  }

  private save(change: (project: string) => Observable<Budget>): void {
    const project = this.project();
    if (!project) return;
    this.saving.set(true);
    this.saveFailed.set(false);
    change(project)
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

function isPricesGone(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.error?.code === 'prices-gone';
}
