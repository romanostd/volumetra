import { httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  resource,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { BudgetEditor } from '../budget/budget-editor';
import { BudgetPrices } from '../budget/budget-prices';
import { BudgetStatus } from '../budget/budget-status';
import { ModelWorkspace } from '../explore/model-workspace';
import { WorkspaceModel } from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff } from '../takeoff/takeoff';
import { ImportsApi } from './imports-api';
import { LocalModels } from './local-models';

@Component({
  selector: 'app-imported-model',
  imports: [BudgetPrices, BudgetStatus, ModelWorkspace, RouterLink],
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
  protected readonly costs = new BudgetEditor(() =>
    this.isReadable() ? { kind: 'imports', id: this.id() } : undefined,
  );

  constructor() {
    effect((onCleanup) => {
      const url = this.modelUrl();
      onCleanup(() => url && URL.revokeObjectURL(url));
    });
  }
}
