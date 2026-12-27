import {
  ChangeDetectionStrategy,
  Component,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  linkedSignal,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Budget, BudgetChoice, BudgetItem } from '../budget/budget';
import { BudgetTable } from '../budget/budget-table';
import { I18n } from '../i18n/i18n';
import { Appearance, ViewDirection } from '../model-viewer/ifc-viewer';
import { ModelViewer } from '../model-viewer/model-viewer';
import { ElementPanel } from '../takeoff/element-panel';
import { ModelTakeoff, isMeasured } from '../takeoff/takeoff';
import { TakeoffTable } from '../takeoff/takeoff-table';

/** O 3D de um lado e os dados do outro, com a mesma seleção. Serve aos exemplos e aos envios. */
@Component({
  selector: 'app-model-workspace',
  imports: [BudgetTable, ElementPanel, ModelViewer, TakeoffTable],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './model-workspace.css',
  template: `
    @let text = i18n.messages();
    <section class="model" [attr.aria-label]="text.viewer.region">
      @if (modelUrl(); as url) {
        <app-model-viewer
          [modelUrl]="url"
          [from]="from()"
          [appearance]="appearance()"
          (picked)="pickInModel($event)"
        />
      } @else {
        <ng-content select="[instead-of-model]" />
      }
    </section>
    <section class="data">
      <div class="about">
        <h1>{{ heading() }}</h1>
        @if (coverage(); as count) {
          <p>{{ text.coverage(i18n.number(count.withQuantity), i18n.number(count.total)) }}</p>
        }
        @if (takeoff()?.elements?.length) {
          <label>
            <input
              type="checkbox"
              [checked]="markMissing()"
              (change)="markMissing.set(!markMissing())"
            />
            {{ text.explore.markMissing }}
          </label>
        }
        @if (roof().length) {
          <label>
            <input type="checkbox" [checked]="hideRoof()" (change)="hideRoof.set(!hideRoof())" />
            {{ text.explore.hideRoof }}
          </label>
        }
      </div>
      <ng-content />
      @if (takeoff(); as loaded) {
        <app-element-panel
          [globalId]="selectedId()"
          [element]="selected()"
          [selectedLine]="selectedLine() ? selectedIds().length : undefined"
          [line]="budget() && currentLine()"
          [items]="budget()?.items ?? []"
          (budgetRequested)="showInBudget($event)"
        />
        <fieldset>
          <legend>{{ text.budget.show }}</legend>
          @for (option of tables; track option) {
            <label>
              <input
                type="radio"
                name="table"
                [checked]="table() === option"
                (change)="table.set(option)"
              />
              {{ text[option].title }}
            </label>
          }
        </fieldset>
        @if (table() === 'takeoff') {
          <app-takeoff-table
            [takeoff]="loaded"
            [selectedId]="selectedId()"
            (selected)="pickInList($event)"
            (lineSelected)="pickLine($event)"
          />
        } @else {
          @if (budget(); as current) {
            <app-budget-table
              [takeoff]="loaded"
              [budget]="current"
              [currentLine]="currentLine()"
              [selectedLine]="selectedLine()"
              [editable]="editable()"
              [busy]="busy()"
              (lineSelected)="pickLine($event)"
              (added)="itemAdded.emit($event)"
              (removed)="itemRemoved.emit($event)"
            >
              <ng-content select="[budget-note]" />
            </app-budget-table>
          }
          <ng-content select="[instead-of-budget]" />
        }
      }
      <ng-content select="[credit]" />
    </section>
  `,
})
export class ModelWorkspace {
  readonly heading = input.required<string>();
  readonly modelUrl = input.required<string | null>();
  readonly takeoff = input.required<ModelTakeoff | undefined>();
  readonly budget = input<Budget>();
  readonly editable = input(false);
  readonly busy = input(false);
  readonly itemAdded = output<BudgetChoice>();
  readonly itemRemoved = output<BudgetItem>();
  readonly from = input<ViewDirection>([0.7, 0.45, 0.85]);
  /** GlobalIds das águas do telhado, que podem sair da frente. */
  readonly roof = input<readonly string[]>([]);
  readonly startsWithoutRoof = input(false);
  /** Só aparecem se forem escolhidos na lista. */
  readonly outOfTheWay = input<readonly string[]>([]);

  protected readonly i18n = inject(I18n);
  protected readonly tables = ['budget', 'takeoff'] as const;
  protected readonly table = signal<(typeof this.tables)[number]>('budget');
  private readonly budgetTable = viewChild(BudgetTable);
  /** Um elemento ou uma linha inteira, nunca os dois. */
  protected readonly selectedId = signal<string | null>(null);
  protected readonly selectedLine = signal<string | undefined>(undefined);
  protected readonly markMissing = signal(false);
  protected readonly hideRoof = linkedSignal(() => this.startsWithoutRoof());
  private readonly isolate = signal(false);
  private readonly injector = inject(Injector);

  private readonly byId = computed(
    () => new Map((this.takeoff()?.elements ?? []).map((element) => [element.globalId, element])),
  );
  protected readonly selected = computed(() => this.byId().get(this.selectedId() ?? ''));
  private readonly lineOf = computed(
    () =>
      new Map(
        (this.takeoff()?.lines ?? []).flatMap(({ elementIds }) =>
          elementIds.map((id) => [id, elementIds] as const),
        ),
      ),
  );
  protected readonly selectedIds = computed<readonly string[]>(() => {
    const [line, element] = [this.selectedLine(), this.selectedId()];
    if (line) return this.lineOf().get(line) ?? [];
    return element ? [element] : [];
  });
  protected readonly currentLine = computed(() => this.lineOf().get(this.selectedIds()[0])?.[0]);
  private readonly missingIds = computed(() =>
    [...this.byId().values()]
      .filter((element) => !isMeasured(element))
      .map((element) => element.globalId),
  );
  protected readonly coverage = computed(() => {
    const total = this.byId().size;
    return total ? { withQuantity: total - this.missingIds().length, total } : undefined;
  });
  /** O que a pessoa escolheu aparece, mesmo que seja o telhado. */
  private readonly hiddenIds = computed(() =>
    [...this.outOfTheWay(), ...(this.hideRoof() ? this.roof() : [])].filter(
      (id) => !this.selectedIds().includes(id),
    ),
  );
  protected readonly appearance = computed<Appearance>(() => ({
    selected: this.selectedIds(),
    isolate: this.isolate(),
    marked: this.markMissing() ? this.missingIds() : [],
    hidden: this.hiddenIds(),
  }));

  protected pickInModel(globalId: string | null): void {
    this.isolate.set(false);
    this.selectElement(globalId);
  }

  /** Quem escolhe na lista não sabe onde o elemento está; por isso o resto esmaece. */
  protected pickInList(globalId: string): void {
    this.isolate.set(true);
    this.selectElement(globalId);
  }

  protected pickLine(line: string): void {
    this.isolate.set(true);
    this.selectedId.set(null);
    this.selectedLine.set(line);
  }

  protected showInBudget(line: string): void {
    this.table.set('budget');
    afterNextRender(() => this.budgetTable()?.focusLine(line), { injector: this.injector });
  }

  private selectElement(globalId: string | null): void {
    this.selectedLine.set(undefined);
    this.selectedId.set(globalId);
  }
}
