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
import { concatMap, finalize, from, scan } from 'rxjs';
import { BudgetEditor } from '../budget/budget-editor';
import { BudgetPrices } from '../budget/budget-prices';
import { BudgetStatus } from '../budget/budget-status';
import { ModelWorkspace } from '../explore/model-workspace';
import { WorkspaceModel } from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { ImportView, ImportsApi } from '../imports/imports-api';
import { LocalModels } from '../imports/local-models';
import { ProjectTakeoff } from '../takeoff/takeoff';
import { ProjectDefinition, ProjectView, ProjectsApi } from './projects-api';

@Component({
  selector: 'app-project',
  imports: [BudgetPrices, BudgetStatus, ModelWorkspace, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './project.html',
  styleUrl: './project.css',
})
export class Project {
  readonly id = input.required<string>();

  protected readonly i18n = inject(I18n);
  private readonly projects = inject(ProjectsApi);
  private readonly imports = inject(ImportsApi);
  private readonly localModels = inject(LocalModels);
  private readonly destroyRef = inject(DestroyRef);

  private readonly loaded = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.projects.find(params),
  });
  protected readonly notFound = computed(() => this.loaded.error() !== undefined);
  protected readonly project = computed(() =>
    this.loaded.hasValue() ? this.loaded.value() : undefined,
  );
  private readonly modelIds = computed(() => this.project()?.models.map(({ id }) => id), {
    equal: (a, b) => a?.join() === b?.join(),
  });

  private readonly progress = rxResource({
    params: () => this.modelIds(),
    stream: ({ params }) =>
      from(params).pipe(
        concatMap((id) => this.imports.follow(id)),
        scan(
          (views, view) => new Map(views).set(view.id, view),
          new Map() as ReadonlyMap<string, ImportView>,
        ),
      ),
  });
  protected readonly files = computed(() => {
    const latest = this.progress.hasValue() ? this.progress.value() : undefined;
    return (this.project()?.models ?? []).map((view) => latest?.get(view.id) ?? view);
  });
  protected readonly unfinished = computed(() =>
    this.files().filter(({ status, outdated }) => status !== 'Completed' || outdated),
  );
  protected readonly unread = computed(() =>
    this.files().reduce((total, { problems }) => total + problems, 0),
  );
  private readonly isReadable = computed(
    () => this.files().length > 0 && !this.unfinished().length,
  );
  protected readonly takeoff = httpResource<ProjectTakeoff>(() =>
    this.isReadable() ? this.projects.takeoff(this.id()) : undefined,
  );
  protected readonly measured = computed(() =>
    this.takeoff.hasValue() ? this.takeoff.value() : undefined,
  );

  protected readonly costs = new BudgetEditor(() =>
    this.isReadable() ? { kind: 'projects', id: this.id() } : undefined,
  );

  protected readonly building = signal(1);
  protected readonly blobs = resource({
    params: () => this.modelIds(),
    loader: ({ params, abortSignal }) => this.openLocally(params, abortSignal),
  });
  private readonly urls = computed(() => {
    const blobs = this.blobs.hasValue() ? this.blobs.value() : new Map<string, Blob>();
    return new Map([...blobs].map(([id, blob]) => [id, URL.createObjectURL(blob)]));
  });
  protected readonly models = computed<WorkspaceModel[]>(() =>
    this.files().map(({ id, fileName }) => ({
      id,
      name: fileName,
      url: this.urls().get(id) ?? null,
      takeoff: this.measured()?.models.find(({ modelId }) => modelId === id)?.takeoff,
    })),
  );

  protected readonly saving = signal(false);
  protected readonly saveFailed = signal(false);

  constructor() {
    effect((onCleanup) => {
      const urls = this.urls();
      onCleanup(() => urls.forEach((url) => URL.revokeObjectURL(url)));
    });
  }

  protected countRepetitions(countRepetitions: boolean): void {
    this.change({ countRepetitions });
  }

  protected removeModel(id: string): void {
    this.change({ modelIds: this.modelIds()?.filter((other) => other !== id) });
  }

  private change(change: Partial<ProjectDefinition>): void {
    const project = this.project();
    if (!project) return;
    this.saving.set(true);
    this.saveFailed.set(false);
    this.projects
      .save(project.id, { ...definitionOf(project), ...change })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (saved) => {
          this.loaded.set(saved);
          this.takeoff.reload();
          this.costs.budget.reload();
        },
        error: () => this.saveFailed.set(true),
      });
  }

  private async openLocally(
    ids: readonly string[],
    signal: AbortSignal,
  ): Promise<ReadonlyMap<string, Blob>> {
    const blobs = new Map<string, Blob>();
    for (const [index, id] of ids.entries()) {
      this.building.set(index + 1);
      const blob = await this.localModels.open(id, signal).catch(() => null);
      signal.throwIfAborted();
      if (blob) blobs.set(id, blob);
    }
    return blobs;
  }
}

function definitionOf({ name, models, countRepetitions }: ProjectView): ProjectDefinition {
  return { name, modelIds: models.map(({ id }) => id), countRepetitions };
}
