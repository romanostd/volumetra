import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FederatedElement, WorkspaceModel, elementsOf } from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { ElementRef, elementKey } from '../selection/element-ref';
import { isAdding } from '../selection/is-adding';
import { TakeoffLine, isMeasured } from './takeoff';

interface Line extends TakeoffLine {
  id: string;
  model: WorkspaceModel;
  elements: ElementRef[];
}

interface Group {
  name: string;
  lines: Line[];
  count: number;
  missing: number;
}

export interface ElementChoice {
  readonly element: ElementRef;
  readonly adding: boolean;
}

@Component({
  selector: 'app-takeoff-table',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './takeoff-table.html',
  styleUrl: './takeoff-table.css',
})
export class TakeoffTable {
  readonly models = input.required<readonly WorkspaceModel[]>();
  readonly selection = input.required<readonly ElementRef[]>();
  readonly picked = output<ElementChoice>();
  readonly lineSelected = output<readonly ElementRef[]>();

  protected readonly i18n = inject(I18n);
  protected readonly opened = signal<ReadonlySet<string>>(new Set());

  private readonly byKey = computed(
    () => new Map(elementsOf(this.models()).map((element) => [elementKey(element), element])),
  );

  private readonly selectedKeys = computed(() => new Set(this.selection().map(elementKey)));

  protected readonly groups = computed<Group[]>(() =>
    [...Map.groupBy(this.lines(), (line) => this.i18n.typeName(line.type))]
      .map(([name, lines]) => {
        const elements = lines.flatMap((line) => line.elements);
        return {
          name,
          lines,
          count: elements.length,
          missing: elements.filter((element) => this.isMissing(element)).length,
        };
      })
      .sort((a, b) => a.name.localeCompare(b.name, this.i18n.language())),
  );

  protected nameOf(element: ElementRef): string {
    return this.find(element)?.name ?? this.i18n.messages().element.noName;
  }

  protected isSelected(element: ElementRef): boolean {
    return this.selectedKeys().has(elementKey(element));
  }

  protected pick(element: ElementRef, event: MouseEvent): void {
    this.picked.emit({ element, adding: isAdding(event) });
  }

  protected toggleGroup(name: string, event: Event): void {
    this.toggle(name, (event.target as HTMLDetailsElement).open);
  }

  protected toggleLine({ id, elements }: Line, open: boolean): void {
    this.toggle(id, open);
    if (open) this.lineSelected.emit(elements);
  }

  private lines(): Line[] {
    return this.models().flatMap((model) =>
      (model.takeoff?.lines ?? []).map((line) => {
        const elements = line.elementIds.map((globalId) => ({ modelId: model.id, globalId }));
        return { ...line, model, elements, id: elementKey(elements[0]) };
      }),
    );
  }

  private find(element: ElementRef): FederatedElement | undefined {
    return this.byKey().get(elementKey(element));
  }

  private isMissing(element: ElementRef): boolean {
    const found = this.find(element);
    return found !== undefined && !isMeasured(found);
  }

  private toggle(key: string, open: boolean): void {
    this.opened.update((keys) => {
      const next = new Set(keys);
      if (open) next.add(key);
      else next.delete(key);
      return next;
    });
  }
}
