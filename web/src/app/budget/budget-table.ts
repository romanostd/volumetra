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
import { FederatedLine, WorkspaceModel, lineKey, linesOf } from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { Budget, BudgetChoice, BudgetItem } from './budget';
import { CompositionPicker } from './composition-picker';

interface Row {
  line: FederatedLine;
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
  readonly models = input.required<readonly WorkspaceModel[]>();
  readonly budget = input.required<Budget>();
  readonly currentLine = input.required<string | undefined>();
  readonly selectedLine = input.required<string | undefined>();
  readonly editable = input(false);
  readonly busy = input(false);
  readonly lineSelected = output<string>();
  readonly added = output<BudgetChoice>();
  readonly removed = output<BudgetItem>();
  readonly suggestionsConfirmed = output();

  protected readonly i18n = inject(I18n);
  protected readonly adding = signal<string | undefined>(undefined);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  private readonly rows = computed<Row[]>(() => {
    const items = Map.groupBy(this.budget().items, (item) => lineKey(item.model, item.line));
    return linesOf(this.models()).map((line) => ({ line, items: items.get(line.key) ?? [] }));
  });
  protected readonly withoutLine = computed(() =>
    this.budget().items.filter(({ issue }) => issue === 'LineGone'),
  );
  protected readonly suggestions = computed(() =>
    this.budget().items.filter(({ suggestedFrom }) => suggestedFrom !== null),
  );
  protected readonly suggestedCost = computed(() =>
    this.suggestions().reduce((sum, { total }) => sum + (total ?? 0), 0),
  );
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
      if (this.changedLine) this.returnFocus(this.changedLine);
      this.changedLine = undefined;
    });
  }

  focusLine(line: string): void {
    if (this.unpriced().some((row) => row.line.key === line)) this.showsUnpriced.set(true);
    this.focus(`[data-line="${CSS.escape(line)}"]`);
  }

  protected asRows(rows: unknown): Row[] {
    return rows as Row[];
  }

  protected confirm(choice: BudgetChoice): void {
    this.changedLine = lineKey(choice.model, choice.line);
    this.added.emit(choice);
    this.stopAdding(this.changedLine);
  }

  protected confirmSuggestion(item: BudgetItem): void {
    const { model, line, code: composition, measure, factor } = item;
    this.confirm({ model, line, composition, measure, factor });
  }

  protected confirmSuggestions(): void {
    this.suggestionsConfirmed.emit();
    this.focus('h2');
  }

  protected remove(item: BudgetItem): void {
    this.changedLine = lineKey(item.model, item.line);
    this.removed.emit(item);
  }

  protected stopAdding(line: string): void {
    this.adding.set(undefined);
    this.focus(`[data-line="${CSS.escape(line)}"]`);
  }

  private returnFocus(line: string): void {
    if (this.rows().some((row) => row.line.key === line)) this.focusLine(line);
    else this.focus('h2');
  }

  private focus(selector: string): void {
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}
