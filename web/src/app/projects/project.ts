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
import { Router, RouterLink } from '@angular/router';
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
import { ModelImport } from './model-import';
import { ProjectSettings } from './project-settings';
import { MAX_MODELS, ProjectDefinition, ProjectView, ProjectsApi } from './projects-api';

@Component({
  selector: 'app-project',
  imports: [BudgetPrices, BudgetStatus, ModelImport, ModelWorkspace, ProjectSettings, RouterLink],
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
  private readonly router = inject(Router);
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
  protected readonly isEmpty = computed(() => this.project()?.models.length === 0);
  private readonly isReadable = computed(
    () => this.files().length > 0 && !this.unfinished().length,
  );
  protected readonly takeoff = httpResource<ProjectTakeoff>(() =>
    this.isReadable() ? this.projects.takeoff(this.id()) : undefined,
  );
  protected readonly measured = computed(() =>
    this.takeoff.hasValue() ? this.takeoff.value() : undefined,
  );

  protected readonly hasNoElements = computed(() =>
    this.measured()?.models.every(({ takeoff }) => !takeoff.elements.length),
  );

  protected readonly costs = new BudgetEditor(() => (this.isReadable() ? this.id() : undefined));

  protected readonly maxModels = MAX_MODELS;
  protected readonly importing = signal(false);
  private readonly timesImported = signal(0);
  protected readonly building = signal(1);
  protected readonly blobs = resource({
    params: () => {
      const ids = this.modelIds();
      return ids && { ids, timesImported: this.timesImported() };
    },
    loader: ({ params, abortSignal }) => this.openLocally(params.ids, abortSignal),
  });
  private readonly unbuilt = signal<readonly string[]>([]);
  private readonly without3d = computed(() => {
    const blobs = this.blobs.hasValue() ? this.blobs.value() : undefined;
    return blobs ? this.files().filter(({ id }) => !blobs.has(id)) : [];
  });
  protected readonly notHere = computed(() =>
    this.without3d().filter(({ id }) => !this.unbuilt().includes(id)),
  );
  protected readonly notConverted = computed(() =>
    this.without3d().filter(({ id }) => this.unbuilt().includes(id)),
  );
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
  protected readonly hasTooMany = signal(false);

  constructor() {
    effect((onCleanup) => {
      const urls = this.urls();
      onCleanup(() => urls.forEach((url) => URL.revokeObjectURL(url)));
    });
  }

  protected namesOf(files: readonly ImportView[]): string {
    return this.i18n.list(files.map(({ fileName }) => fileName));
  }

  protected addModels(imported: readonly ImportView[]): void {
    const modelIds = [...new Set([...(this.modelIds() ?? []), ...imported.map(({ id }) => id)])];
    this.hasTooMany.set(modelIds.length > MAX_MODELS);
    if (this.hasTooMany()) return;
    this.importing.set(false);
    this.timesImported.update((times) => times + 1);
    this.change({ modelIds });
  }

  protected rename(name: string): void {
    this.change({ name });
  }

  protected delete(): void {
    this.saving.set(true);
    this.saveFailed.set(false);
    this.projects
      .delete(this.id())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigate(['/'], { replaceUrl: true }),
        error: () => this.saveFailed.set(true),
      });
  }

  protected savePreview(image: Blob): void {
    void this.localModels.savePreview(this.id(), image);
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
    const unbuilt: string[] = [];
    for (const [index, id] of ids.entries()) {
      this.building.set(index + 1);
      try {
        const blob = await this.localModels.open(id, signal);
        if (blob) blobs.set(id, blob);
      } catch {
        unbuilt.push(id);
      }
      signal.throwIfAborted();
    }
    this.unbuilt.set(unbuilt);
    return blobs;
  }
}

function definitionOf({ name, models, countRepetitions }: ProjectView): ProjectDefinition {
  return { name, modelIds: models.map(({ id }) => id), countRepetitions };
}
