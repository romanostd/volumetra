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

@Component({
  selector: 'app-takeoff-table',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './takeoff-table.html',
  styleUrl: './takeoff-table.css',
})
export class TakeoffTable {
  readonly takeoff = input.required<ModelTakeoff>();
  readonly selectedId = input.required<string | null>();
  readonly selected = output<string>();
  readonly lineSelected = output<string>();

  protected readonly i18n = inject(I18n);
  protected readonly opened = signal<ReadonlySet<string>>(new Set());

  protected readonly byId = computed(
    () =>
      new Map<string, TakeoffElement>(
        this.takeoff().elements.map((element) => [element.globalId, element]),
      ),
  );

  protected readonly groups = computed<Group[]>(() => {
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
