import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { BuildingElement } from '../examples/building-element';
import { I18n } from '../i18n/i18n';

interface Group {
  name: string;
  elements: BuildingElement[];
  missing: number;
}

@Component({
  selector: 'app-element-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './element-list.css',
  template: `
    @let text = i18n.messages();
    <h2>{{ text.list.title }}</h2>
    @for (group of groups(); track group.name) {
      <details (toggle)="toggle(group.name, $event)">
        <summary>
          <span>{{ group.name }}</span>
          @if (group.missing) {
            <small class="missing">{{ text.list.missing(i18n.number(group.missing)) }}</small>
          }
          <span class="count">{{ i18n.number(group.elements.length) }}</span>
        </summary>
        @if (opened().has(group.name)) {
          <ul>
            @for (element of group.elements; track element.globalId) {
              <li>
                <button
                  type="button"
                  [attr.aria-pressed]="element.globalId === selectedId()"
                  (click)="selected.emit(element.globalId)"
                >
                  {{ element.name ?? text.element.noName }}
                </button>
              </li>
            }
          </ul>
        }
      </details>
    }
  `,
})
export class ElementList {
  readonly elements = input.required<readonly BuildingElement[]>();
  readonly selectedId = input.required<string | null>();
  readonly selected = output<string>();

  protected readonly i18n = inject(I18n);
  /** Só o grupo aberto vira HTML: o prédio tem centenas de itens em cada tipo. */
  protected readonly opened = signal<ReadonlySet<string>>(new Set());

  protected readonly groups = computed<Group[]>(() => {
    const byName = Map.groupBy(this.elements(), (element) => this.i18n.typeName(element.type));
    return [...byName]
      .map(([name, elements]) => ({
        name,
        elements,
        missing: elements.filter((element) => !element.quantities.length).length,
      }))
      .sort((a, b) => a.name.localeCompare(b.name, this.i18n.language()));
  });

  protected toggle(name: string, event: Event): void {
    const { open } = event.target as HTMLDetailsElement;
    this.opened.update((names) => {
      const next = new Set(names);
      if (open) next.add(name);
      else next.delete(name);
      return next;
    });
  }
}
