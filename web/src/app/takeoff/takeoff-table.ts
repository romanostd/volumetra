import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff, TakeoffElement, TakeoffLine, isMeasured } from './takeoff';

interface Group {
  name: string;
  lines: (TakeoffLine & { id: string })[];
  count: number;
  missing: number;
}

/** O quantitativo inteiro em tabelas, e também o caminho para escolher um elemento sem o 3D. */
@Component({
  selector: 'app-takeoff-table',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './takeoff-table.css',
  template: `
    @let text = i18n.messages();
    <h2>{{ text.takeoff.title }}</h2>
    <details class="rules">
      <summary>{{ text.takeoff.rulesTitle }}</summary>
      <ul>
        @for (rule of text.takeoff.rules; track $index) {
          <li>{{ rule }}</li>
        }
      </ul>
    </details>
    @for (group of groups(); track group.name) {
      <details class="group" (toggle)="toggleGroup(group.name, $event)">
        <summary>
          <span>{{ group.name }}</span>
          @if (group.missing) {
            <small class="missing">{{ text.takeoff.missing(i18n.number(group.missing)) }}</small>
          }
          <span class="count">{{ i18n.number(group.count) }}</span>
        </summary>
        @if (opened().has(group.name)) {
          <table [attr.aria-label]="group.name">
            <thead>
              <tr>
                <th scope="col">{{ text.takeoff.typeAndMaterial }}</th>
                <th scope="col">{{ text.takeoff.total }}</th>
              </tr>
            </thead>
            <tbody>
              @for (line of group.lines; track line.id) {
                @let isOpen = opened().has(line.id);
                <tr>
                  <th scope="row">
                    <button
                      type="button"
                      class="line"
                      [attr.aria-expanded]="isOpen"
                      (click)="toggleLine(line.id, !isOpen)"
                    >
                      {{ line.typeName ?? text.takeoff.noTypeName }}
                    </button>
                    @for (material of line.materials; track $index) {
                      <small>{{ i18n.material(material) }}</small>
                    } @empty {
                      <small>{{ text.takeoff.noMaterial }}</small>
                    }
                  </th>
                  <td>
                    <span class="total">{{
                      text.takeoff.units(i18n.number(line.elementIds.length))
                    }}</span>
                    @for (total of line.totals; track total.name) {
                      <span class="total">
                        {{ i18n.number(total.value) }} {{ total.unit }}
                        <small>
                          {{ i18n.quantityName(total.name) }}
                          @if (total.elements < line.elementIds.length) {
                            <span class="missing">{{
                              text.takeoff.partial(
                                i18n.number(total.elements),
                                i18n.number(line.elementIds.length)
                              )
                            }}</span>
                          }
                        </small>
                      </span>
                    } @empty {
                      <small class="missing">{{ text.takeoff.noTotal }}</small>
                    }
                  </td>
                </tr>
                @if (isOpen) {
                  <tr>
                    <td colspan="2" class="elements">
                      <ul>
                        @for (id of line.elementIds; track id) {
                          <li>
                            <button
                              type="button"
                              class="element"
                              [attr.aria-pressed]="id === selectedId()"
                              (click)="selected.emit(id)"
                            >
                              {{ byId().get(id)?.name ?? text.element.noName }}
                            </button>
                          </li>
                        }
                      </ul>
                    </td>
                  </tr>
                }
              }
            </tbody>
          </table>
        }
      </details>
    }
  `,
})
export class TakeoffTable {
  readonly takeoff = input.required<ModelTakeoff>();
  readonly selectedId = input.required<string | null>();
  readonly selected = output<string>();
  /** Linha aberta, pelo GlobalId do primeiro elemento. */
  readonly lineSelected = output<string>();

  protected readonly i18n = inject(I18n);
  /** Só o que está aberto vira HTML: o prédio tem centenas de itens em cada tipo. */
  protected readonly opened = signal<ReadonlySet<string>>(new Set());

  protected readonly byId = computed(
    () =>
      new Map<string, TakeoffElement>(
        this.takeoff().elements.map((element) => [element.globalId, element]),
      ),
  );

  protected readonly groups = computed<Group[]>(() => {
    // Um elemento só está em uma linha; por isso o primeiro deles identifica a linha.
    const lines = this.takeoff().lines.map((line) => ({ ...line, id: line.elementIds[0] }));
    return [...Map.groupBy(lines, (line) => this.i18n.typeName(line.type))]
      .map(([name, lines]) => {
        const elements = lines.flatMap((line) => line.elementIds.map((id) => this.byId().get(id)));
        return {
          name,
          lines,
          count: elements.length,
          missing: elements.filter((element) => element && !isMeasured(element)).length,
        };
      })
      .sort((a, b) => a.name.localeCompare(b.name, this.i18n.language()));
  });

  protected toggleGroup(name: string, event: Event): void {
    this.toggle(name, (event.target as HTMLDetailsElement).open);
  }

  protected toggleLine(id: string, open: boolean): void {
    this.toggle(id, open);
    if (open) this.lineSelected.emit(id);
  }

  protected toggle(key: string, open: boolean): void {
    this.opened.update((keys) => {
      const next = new Set(keys);
      if (open) next.add(key);
      else next.delete(key);
      return next;
    });
  }
}
