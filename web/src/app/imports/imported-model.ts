import { httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  resource,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Observable, finalize } from 'rxjs';
import { Budget, BudgetChoice, BudgetItem, CostReference } from '../budget/budget';
import { BudgetsApi } from '../budget/budgets-api';
import { SinapiUpload } from '../budget/sinapi-upload';
import { ModelWorkspace } from '../explore/model-workspace';
import { WorkspaceModel } from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff } from '../takeoff/takeoff';
import { ImportsApi } from './imports-api';
import { LocalModels } from './local-models';

@Component({
  selector: 'app-imported-model',
  imports: [ModelWorkspace, RouterLink, SinapiUpload],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './imported-model.html',
  styleUrl: './imported-model.css',
})
export class ImportedModel {
  readonly id = input.required<string>();

  protected readonly i18n = inject(I18n);
  private readonly api = inject(ImportsApi);
  private readonly localModels = inject(LocalModels);

  private readonly progress = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.api.follow(params),
  });
  protected readonly view = computed(() =>
    this.progress.hasValue() ? this.progress.value() : undefined,
  );
  protected readonly notFound = computed(() => this.progress.error() !== undefined);

  protected readonly model = resource({
    params: () => this.id(),
    loader: ({ params, abortSignal }) => this.localModels.open(params, abortSignal),
  });
  protected readonly modelUrl = computed(() => {
    const model = this.model.hasValue() ? this.model.value() : null;
    return model && URL.createObjectURL(model);
  });

  private readonly isReadable = computed(() => {
    const view = this.view();
    return view?.status === 'Completed' && !view.outdated;
  });
  protected readonly takeoff = httpResource<ModelTakeoff>(() =>
    this.isReadable() ? this.api.takeoff(this.id()) : undefined,
  );
  protected readonly models = computed<WorkspaceModel[]>(() => [
    {
      id: this.id(),
      name: this.view()?.fileName ?? '',
      url: this.modelUrl(),
      takeoff: this.takeoff.hasValue() ? this.takeoff.value() : undefined,
    },
  ]);
  private readonly budgets = inject(BudgetsApi);
  protected readonly budget = httpResource<Budget>(() =>
    this.isReadable() ? this.budgets.budget(this.id()) : undefined,
  );
  protected readonly references = httpResource<CostReference[]>(() =>
    this.isReadable() ? this.budgets.references() : undefined,
  );
  private readonly destroyed = inject(DestroyRef);
  protected readonly saving = signal(false);
  protected readonly saveFailed = signal(false);

  constructor() {
    effect((onCleanup) => {
      const url = this.modelUrl();
      onCleanup(() => url && URL.revokeObjectURL(url));
    });
  }

  protected addItem(choice: BudgetChoice): void {
    this.save(this.budgets.setItem(this.id(), choice));
  }

  protected removeItem({ line, code }: BudgetItem): void {
    this.save(this.budgets.removeItem(this.id(), line, code));
  }

  protected changeReference(reference: string): void {
    this.save(this.budgets.setReference(this.id(), reference));
  }

  protected useReference(reference: string): void {
    this.references.reload();
    this.changeReference(reference);
  }

  private save(change: Observable<Budget>): void {
    this.saving.set(true);
    this.saveFailed.set(false);
    change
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
