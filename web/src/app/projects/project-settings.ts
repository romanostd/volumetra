import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
} from '@angular/core';
import { FormField, form, maxLength } from '@angular/forms/signals';
import { I18n } from '../i18n/i18n';
import { ImportView } from '../imports/imports-api';
import { ConfirmButton } from './confirm-button';
import { MAX_NAME_LENGTH } from './projects-api';

@Component({
  selector: 'app-project-settings',
  imports: [ConfirmButton, FormField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './project-settings.html',
  styleUrl: './project-settings.css',
})
export class ProjectSettings {
  readonly name = input.required<string>();
  readonly files = input.required<readonly ImportView[]>();
  readonly busy = input(false);
  readonly renamed = output<string>();
  readonly modelRemoved = output<string>();
  readonly deleted = output();

  protected readonly i18n = inject(I18n);
  protected readonly fields = form(
    linkedSignal(() => ({ name: this.name() })),
    (project) => maxLength(project.name, MAX_NAME_LENGTH),
  );
  private readonly typed = computed(() => this.fields.name().value().trim());
  protected readonly canRename = computed(
    () => !!this.typed() && this.typed() !== this.name() && !this.busy(),
  );

  protected rename(event: Event): void {
    event.preventDefault();
    if (this.canRename()) this.renamed.emit(this.typed());
  }
}
