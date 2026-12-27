import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { I18n } from '../i18n/i18n';
import type { ElementRef } from '../selection/element-ref';
import { elementKey } from '../selection/element-ref';
import type { Repetition } from '../takeoff/takeoff';
import type { Overlap } from './overlaps';
import type { FederatedElement, WorkspaceModel } from './workspace-model';

@Component({
  selector: 'app-repetitions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './repetitions.html',
  styleUrl: './repetitions.css',
})
export class Repetitions {
  readonly models = input.required<readonly WorkspaceModel[]>();
  readonly elements = input.required<readonly FederatedElement[]>();
  readonly repetitions = input.required<readonly Repetition[]>();
  readonly overlaps = input.required<readonly Overlap[]>();
  readonly countsAll = input(false);
  readonly editable = input(false);
  readonly busy = input(false);
  readonly countsAllChange = output<boolean>();
  readonly picked = output<readonly ElementRef[]>();

  protected readonly i18n = inject(I18n);
  private readonly modelNames = computed(
    () => new Map(this.models().map(({ id, name }) => [id, name])),
  );
  private readonly elementNames = computed(
    () => new Map(this.elements().map((element) => [elementKey(element), element.name])),
  );
  protected readonly differing = computed(
    () => this.repetitions().filter((repetition) => repetition.hasDifferentQuantities).length,
  );

  protected modelName(id: string): string {
    return this.modelNames().get(id) ?? id;
  }

  protected modelNamesOf(ids: readonly string[]): string {
    return this.i18n.list(ids.map((id) => this.modelName(id)));
  }

  protected nameOf(element: ElementRef): string {
    return this.elementNames().get(elementKey(element)) ?? this.i18n.messages().element.noName;
  }

  protected pickRepetition({ globalId, countedIn, repeatedIn }: Repetition): void {
    this.picked.emit([countedIn, ...repeatedIn].map((modelId) => ({ modelId, globalId })));
  }
}
