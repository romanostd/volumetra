import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { I18n } from '../i18n/i18n';
import { ElementRef } from '../selection/element-ref';
import { Budget } from './budget';
import { InputNeed, estimateAll, estimateSelection } from './estimate';

type Scope = 'all' | 'selection';

@Component({
  selector: 'app-material-list',
  imports: [NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './material-list.css',
  templateUrl: './material-list.html',
})
export class MaterialList {
  readonly budget = input.required<Budget>();
  readonly selection = input.required<readonly ElementRef[]>();

  protected readonly i18n = inject(I18n);
  protected readonly scopes: readonly Scope[] = ['all', 'selection'];
  private readonly hasSelection = computed(() => this.selection().length > 0);
  protected readonly scope = linkedSignal<boolean, Scope>({
    source: this.hasSelection,
    computation: (hasSelection, previous) => (hasSelection ? (previous?.value ?? 'all') : 'all'),
  });
  protected readonly estimate = computed(() =>
    this.scope() === 'all'
      ? estimateAll(this.budget())
      : estimateSelection(this.budget(), this.selection()),
  );

  protected asInputs(inputs: unknown): InputNeed[] {
    return inputs as InputNeed[];
  }
}
