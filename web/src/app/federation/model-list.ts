import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { I18n } from '../i18n/i18n';
import type { WorkspaceModel } from './workspace-model';

@Component({
  selector: 'app-model-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './model-list.html',
  styleUrl: './model-list.css',
})
export class ModelList {
  readonly models = input.required<readonly WorkspaceModel[]>();
  readonly hidden = input.required<readonly string[]>();
  readonly far = input<readonly string[]>([]);
  readonly hiddenChange = output<readonly string[]>();

  protected readonly i18n = inject(I18n);
  protected readonly hiddenNames = computed(() => this.namesOf(this.hidden()));
  protected readonly farNames = computed(() => this.namesOf(this.far()));

  protected toggle(id: string): void {
    const hidden = this.hidden();
    this.hiddenChange.emit(
      hidden.includes(id) ? hidden.filter((other) => other !== id) : [...hidden, id],
    );
  }

  protected showOnly(id: string): void {
    this.hiddenChange.emit(
      this.models()
        .map((model) => model.id)
        .filter((other) => other !== id),
    );
  }

  private namesOf(ids: readonly string[]): string {
    const names = this.models()
      .filter(({ id }) => ids.includes(id))
      .map(({ name }) => name);
    return this.i18n.list(names);
  }
}
