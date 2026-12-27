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
import { MaterialList } from '../budget/material-list';
import { ModelList } from '../federation/model-list';
import { Repetitions } from '../federation/repetitions';
import {
  WorkspaceModel,
  countedElsewhere,
  elementsOf,
  lineKey,
  linesOf,
  overlapsBetween,
} from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { Appearance } from '../model-viewer/appearance';
import { ModelViewer } from '../model-viewer/model-viewer';
import { ViewerToolbar } from '../model-viewer/tools/viewer-toolbar';
import { ViewerTools } from '../model-viewer/tools/viewer-tools';
import { ViewDirection } from '../model-viewer/view-direction';
import { ElementPick, ModelPlacement } from '../model-viewer/viewer-model';
import { ElementRef, elementKey } from '../selection/element-ref';
import { ElementSelection } from '../selection/element-selection';
import { ElementPanel } from '../takeoff/element-panel';
import { similarElements } from '../takeoff/similar-elements';
import { ProjectTakeoff, isMeasured } from '../takeoff/takeoff';
import { ElementChoice, TakeoffTable } from '../takeoff/takeoff-table';

type Tab = 'budget' | 'materials' | 'takeoff' | 'models';

@Component({
  selector: 'app-model-workspace',
  imports: [
    BudgetTable,
    ElementPanel,
    MaterialList,
    ModelList,
    ModelViewer,
    Repetitions,
    TakeoffTable,
    ViewerToolbar,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [ElementSelection, ViewerTools],
  templateUrl: './model-workspace.html',
  styleUrl: './model-workspace.css',
})
export class ModelWorkspace {
  readonly heading = input.required<string>();
  readonly models = input.required<readonly WorkspaceModel[]>();
  readonly project = input<ProjectTakeoff>();
  readonly budget = input<Budget>();
  readonly editable = input(false);
  readonly busy = input(false);
  readonly from = input<ViewDirection>([0.7, 0.45, 0.85]);
  readonly roof = input<readonly string[]>([]);
  readonly startsWithoutRoof = input(false);
  readonly shownOnlyWhenChosen = input<readonly string[]>([]);
  readonly itemAdded = output<BudgetChoice>();
  readonly itemRemoved = output<BudgetItem>();
  readonly suggestionsConfirmed = output();
  readonly countRepetitionsChange = output<boolean>();
  readonly modelRemoved = output<string>();
  readonly previewed = output<Blob>();

  protected readonly i18n = inject(I18n);
  protected readonly selection = inject(ElementSelection);
  protected readonly selectedLine = signal<string | undefined>(undefined);
  protected readonly markMissing = signal(false);
  protected readonly hideRoof = linkedSignal(() => this.startsWithoutRoof());
  protected readonly hiddenModels = signal<readonly string[]>([]);
  protected readonly placement = signal<ModelPlacement | undefined>(undefined);
  private readonly tools = inject(ViewerTools);
  private readonly viewer = viewChild(ModelViewer);
  private readonly budgetTable = viewChild(BudgetTable);
  private readonly injector = inject(Injector);

  protected readonly isFederated = computed(() => this.models().length > 1);
  protected readonly inViewer = computed(() =>
    this.models().flatMap(({ id, url }) => (url ? [{ id, url }] : [])),
  );
  protected readonly hasTakeoffs = computed(
    () => this.models().length > 0 && this.models().every(({ takeoff }) => takeoff !== undefined),
  );

  protected readonly tabs = computed<readonly Tab[]>(
    () => [
      ...(this.hasTakeoffs() ? (['budget', 'materials', 'takeoff'] as const) : []),
      ...(this.editable() || this.isFederated() ? (['models'] as const) : []),
    ],
    { equal: (a, b) => a.join() === b.join() },
  );
  protected readonly chosenTab = linkedSignal<readonly Tab[], Tab | undefined>({
    source: this.tabs,
    computation: (tabs, previous) => tabs.find((tab) => tab === previous?.value),
  });
  protected readonly tab = computed<Tab | undefined>(() => this.chosenTab() ?? this.tabs()[0]);

  protected readonly elements = computed(() => elementsOf(this.models()));
  private readonly elsewhere = computed(() => countedElsewhere(this.project()));
  private readonly counted = computed(() =>
    this.elements().filter((element) => !this.elsewhere().has(elementKey(element))),
  );
  private readonly missing = computed(() =>
    this.counted().filter((element) => !isMeasured(element)),
  );
  protected readonly coverage = computed(() => {
    const total = this.counted().length;
    return total ? { withQuantity: total - this.missing().length, total } : undefined;
  });
  protected readonly overlaps = computed(() => overlapsBetween(this.elements(), this.placement()));

  private readonly byKey = computed(
    () => new Map(this.elements().map((element) => [elementKey(element), element])),
  );
  protected readonly current = computed(() => {
    const ref = this.selection.last();
    if (!ref) return undefined;
    const key = elementKey(ref);
    return {
      globalId: ref.globalId,
      element: this.byKey().get(key),
      modelName: this.isFederated() ? this.nameOfModel(ref.modelId) : undefined,
      countedIn: this.nameOfModel(this.elsewhere().get(key)),
    };
  });

  private readonly lines = computed(() => linesOf(this.models()));
  private readonly lineOf = computed(
    () =>
      new Map(
        this.lines().flatMap(({ key, elements }) =>
          elements.map((element) => [elementKey(element), key] as const),
        ),
      ),
  );
  protected readonly similar = computed(() =>
    similarElements(this.models(), this.selection.items()),
  );
  protected readonly currentLine = computed(() => {
    const element = this.selection.last();
    return element ? this.lineOf().get(elementKey(element)) : undefined;
  });
  protected readonly currentItems = computed(() =>
    (this.budget()?.items ?? []).filter(
      ({ model, line }) => lineKey(model, line) === this.currentLine(),
    ),
  );

  private readonly hidden = computed(() => {
    const ids = [...this.shownOnlyWhenChosen(), ...(this.hideRoof() ? this.roof() : [])];
    return this.models()
      .flatMap(({ id }) => ids.map((globalId) => ({ modelId: id, globalId })))
      .filter((element) => !this.selection.has(element));
  });
  protected readonly appearance = computed<Appearance>(() => ({
    selected: this.selection.items(),
    isolate: this.tools.fading(),
    marked: this.markMissing() ? this.missing() : [],
    hidden: this.hidden(),
  }));

  protected pickInModel({ element, adding }: ElementPick): void {
    this.tools.suggestFade(false);
    if (element) this.choose({ element, adding });
    else if (!adding) this.select([]);
  }

  protected pickInList(choice: ElementChoice): void {
    this.tools.suggestFade(true);
    this.choose(choice);
  }

  protected pickTogether(elements: readonly ElementRef[]): void {
    this.tools.suggestFade(true);
    this.select(elements);
  }

  protected reset(): void {
    this.tools.reset();
    this.select([]);
    this.hiddenModels.set([]);
    this.markMissing.set(false);
    this.hideRoof.set(this.startsWithoutRoof());
    void this.viewer()?.resetView();
  }

  protected pickLine(elements: readonly ElementRef[]): void {
    this.pickTogether(elements);
    this.selectedLine.set(this.lineOf().get(elementKey(elements[0])));
  }

  protected pickBudgetLine(line: string): void {
    const elements = this.lines().find(({ key }) => key === line)?.elements;
    if (elements) this.pickLine(elements);
  }

  protected showInBudget(line: string): void {
    this.chosenTab.set('budget');
    afterNextRender(() => this.budgetTable()?.focusLine(line), { injector: this.injector });
  }

  private choose({ element, adding }: ElementChoice): void {
    if (!adding) return this.select([element]);
    this.selectedLine.set(undefined);
    this.selection.toggle(element);
  }

  protected select(elements: readonly ElementRef[]): void {
    this.selectedLine.set(undefined);
    this.selection.replace(elements);
  }

  private nameOfModel(id: string | undefined): string | undefined {
    return this.models().find((model) => model.id === id)?.name;
  }
}
