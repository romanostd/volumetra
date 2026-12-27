import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18n } from '../i18n/i18n';
import { IfcUploader, SampleFile } from './ifc-uploader';
import { ImportView, ImportsApi } from './imports-api';
import { LocalModels } from './local-models';
import { projectNameOf } from '../projects/project-name';
import { ProjectsApi } from '../projects/projects-api';

const SAMPLE: SampleFile = { url: 'sample.ifc', name: 'casa-exemplo.ifc' };
const SAMPLE_SET: readonly SampleFile[] = [
  SAMPLE,
  { url: 'sample-structural.ifc', name: 'casa-exemplo-estrutura.ifc' },
  { url: 'sample-hvac.ifc', name: 'casa-exemplo-climatizacao.ifc' },
];
const MAX_MODELS_IN_PROJECT = 10;

@Component({
  selector: 'app-upload',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [IfcUploader],
  templateUrl: './upload.html',
  styleUrl: './upload.css',
})
export class Upload {
  protected readonly i18n = inject(I18n);
  protected readonly uploader = inject(IfcUploader);
  private readonly api = inject(ImportsApi);
  private readonly projectsApi = inject(ProjectsApi);
  private readonly router = inject(Router);

  protected readonly sample = SAMPLE;
  protected readonly maxModels = MAX_MODELS_IN_PROJECT;
  protected readonly dragging = signal(false);
  protected readonly list = rxResource({ stream: () => this.api.list() });
  protected readonly imports = computed(() =>
    this.list.hasValue() ? this.list.value().imports : [],
  );
  protected readonly projects = rxResource({ stream: () => this.projectsApi.list() });
  protected readonly together = signal<ReadonlySet<string>>(new Set());
  protected readonly canJoin = computed(
    () => this.together().size >= 2 && this.together().size <= MAX_MODELS_IN_PROJECT,
  );
  protected readonly joining = signal(false);
  protected readonly joinProblem = signal<'joinFailed' | 'projectLimit' | null>(null);
  private readonly maxFileBytes = computed(() =>
    this.list.hasValue() ? this.list.value().limits.maxFileBytes : undefined,
  );
  protected readonly problemMessage = computed(() => {
    const problem = this.uploader.problem();
    if (!problem) return null;
    const { errors, malformed, notSent } = this.i18n.messages().upload;
    const reason = problem.line
      ? malformed(this.i18n.number(problem.line))
      : (errors[problem.code] ?? errors['unavailable']);
    return problem.fileName ? notSent(problem.fileName, reason) : reason;
  });

  constructor() {
    void inject(LocalModels).deleteExpired();
  }

  protected drop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    void this.send(event.dataTransfer?.files);
  }

  protected async sendSample(): Promise<void> {
    await this.open(await this.uploader.uploadSamples([SAMPLE], this.maxFileBytes()));
  }

  protected async sendSampleSet(): Promise<void> {
    await this.open(await this.uploader.uploadSamples(SAMPLE_SET, this.maxFileBytes()));
  }

  protected async send(files: FileList | null | undefined): Promise<void> {
    if (files?.length) {
      await this.open(await this.uploader.uploadAll([...files], this.maxFileBytes()));
    }
  }

  protected toggle(id: string): void {
    this.together.update((ids) => {
      const next = new Set(ids);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }

  protected joinChosen(): Promise<void> {
    const byId = new Map(this.imports().map((view) => [view.id, view]));
    return this.join([...this.together()].flatMap((id) => byId.get(id) ?? []));
  }

  private async open(accepted: readonly ImportView[]): Promise<void> {
    if (accepted.length === 1) {
      await this.router.navigate(['/models', accepted[0].id]);
    } else if (accepted.length) {
      await this.join(accepted);
    } else {
      this.list.reload();
    }
  }

  private async join(models: readonly ImportView[]): Promise<void> {
    this.joining.set(true);
    this.joinProblem.set(null);
    try {
      const project = await firstValueFrom(
        this.projectsApi.save(crypto.randomUUID(), {
          name: projectNameOf(models.map(({ fileName }) => fileName)),
          modelIds: models.map(({ id }) => id),
          countRepetitions: false,
        }),
      );
      await this.router.navigate(['/projects', project.id]);
    } catch (error) {
      const wasRefused =
        error instanceof HttpErrorResponse && error.error?.code === 'project-limit';
      this.joinProblem.set(wasRefused ? 'projectLimit' : 'joinFailed');
      this.list.reload();
    } finally {
      this.joining.set(false);
    }
  }
}
