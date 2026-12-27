import { ChangeDetectionStrategy, Component, computed, inject, resource } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { from, map, switchMap } from 'rxjs';
import { EXAMPLES, exampleFile } from '../examples/examples';
import { I18n } from '../i18n/i18n';
import { LocalModels } from '../imports/local-models';
import { isKnownVisitor } from '../imports/visitor-id';
import { ProjectView, ProjectsApi } from '../projects/projects-api';
import { ProjectPreviews } from './project-previews';

@Component({
  selector: 'app-home',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [ProjectPreviews],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  protected readonly i18n = inject(I18n);
  protected readonly examples = EXAMPLES;
  protected readonly file = exampleFile;
  private readonly api = inject(ProjectsApi);
  private readonly localModels = inject(LocalModels);
  private readonly projectPreviews = inject(ProjectPreviews);

  protected readonly saved = rxResource({
    params: () => (isKnownVisitor() ? 'saved' : undefined),
    stream: () =>
      from(this.localModels.savedKeys()).pipe(
        switchMap((keys) => this.api.list().pipe(map((projects) => ({ keys, projects })))),
      ),
  });
  protected readonly projects = computed(() =>
    this.saved.hasValue() ? this.saved.value().projects : [],
  );
  private readonly previews = resource({
    params: () => (this.saved.hasValue() ? this.saved.value() : undefined),
    loader: async ({ params: { keys, projects } }) => {
      await this.localModels.deleteUnused(keys, idsOf(projects));
      return this.projectPreviews.load(projects);
    },
  });

  protected previewOf(projectId: string): string | undefined {
    return this.previews.hasValue() ? this.previews.value().get(projectId) : undefined;
  }
}

function idsOf(projects: readonly ProjectView[]): readonly string[] {
  return projects.flatMap(({ id, models }) => [id, ...models.map((model) => model.id)]);
}
