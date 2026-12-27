import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormField, form, maxLength } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { I18n } from '../i18n/i18n';
import { MAX_NAME_LENGTH, ProjectsApi } from './projects-api';

@Component({
  selector: 'app-new-project',
  imports: [FormField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './new-project.html',
  styleUrl: './new-project.css',
})
export class NewProject {
  protected readonly i18n = inject(I18n);
  private readonly projects = inject(ProjectsApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly id = crypto.randomUUID();

  protected readonly fields = form(signal({ name: '' }), (project) =>
    maxLength(project.name, MAX_NAME_LENGTH),
  );
  protected readonly name = computed(() => this.fields.name().value().trim());
  protected readonly creating = signal(false);
  protected readonly problem = signal<'createFailed' | 'limitReached' | null>(null);

  protected create(event: Event): void {
    event.preventDefault();
    if (!this.name() || this.creating()) return;
    this.creating.set(true);
    this.problem.set(null);
    this.projects
      .save(this.id, { name: this.name(), modelIds: [], countRepetitions: false })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.creating.set(false)),
      )
      .subscribe({
        next: ({ id }) => void this.router.navigate(['/projects', id], { replaceUrl: true }),
        error: (error: HttpErrorResponse) =>
          this.problem.set(error.error?.code === 'project-limit' ? 'limitReached' : 'createFailed'),
      });
  }
}
