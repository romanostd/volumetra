import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff, TakeoffLine } from '../takeoff/takeoff';
import { Budget, BudgetChoice, BudgetItem } from './budget';
import { CompositionPicker } from './composition-picker';

interface Row {
  id: string;
  line: TakeoffLine;
  items: BudgetItem[];
}

@Component({
  selector: 'app-budget-table',
  imports: [CompositionPicker, NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './budget-table.css',
  templateUrl: './budget-table.html',
})
export class BudgetTable {
  readonly takeoff = input.required<ModelTakeoff>();
  readonly budget = input.required<Budget>();
  readonly currentLine = input.required<string | undefined>();
  readonly selectedLine = input.required<string | undefined>();
  readonly editable = input(false);
  readonly busy = input(false);
  readonly lineSelected = output<string>();
  readonly added = output<BudgetChoice>();
  readonly removed = output<BudgetItem>();

  protected readonly i18n = inject(I18n);
  protected readonly adding = signal<string | undefined>(undefined);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  private readonly rows = computed<Row[]>(() => {
    const items = Map.groupBy(this.budget().items, (item) => item.line);
    return this.takeoff().lines.map((line) => {
      const id = line.elementIds[0];
      return { id, line, items: items.get(id) ?? [] };
    });
  });
  protected readonly priced = computed(() => this.rows().filter((row) => row.items.length));
  protected readonly unpriced = computed(() => this.rows().filter((row) => !row.items.length));
  protected readonly showsUnpriced = linkedSignal<boolean, boolean>({
    source: () => this.editable() && !this.budget().items.length,
    computation: (isEmpty, previous) => isEmpty || (previous?.value ?? false),
  });

  private changedLine?: string;

  constructor() {
    effect(() => {
      this.budget();
      if (this.changedLine) this.focusLine(this.changedLine);
      this.changedLine = undefined;
    });
  }

  focusLine(line: string): void {
    if (this.unpriced().some((row) => row.id === line)) this.showsUnpriced.set(true);
    this.focus(`[data-line="${CSS.escape(line)}"]`);
  }

  protected asRows(rows: unknown): Row[] {
    return rows as Row[];
  }

  protected confirm(choice: BudgetChoice): void {
    this.changedLine = choice.line;
    this.added.emit(choice);
    this.stopAdding(choice.line);
  }

  protected remove(item: BudgetItem): void {
    this.changedLine = item.line;
    this.removed.emit(item);
  }

  protected stopAdding(line: string): void {
    this.adding.set(undefined);
    this.focus(`[data-line="${CSS.escape(line)}"]`);
  }

  private focus(selector: string): void {
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}
