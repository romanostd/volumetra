import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { I18n } from '../i18n/i18n';
import { BudgetItem } from '../budget/budget';
import { CheckedQuantity, TakeoffElement } from './takeoff';

@Component({
  selector: 'app-element-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './element-panel.html',
  styleUrl: './element-panel.css',
})
export class ElementPanel {
  readonly globalId = input.required<string | null>();
  readonly selectedCount = input(1);
  readonly element = input.required<TakeoffElement | undefined>();
  readonly modelName = input<string>();
  readonly countedIn = input<string>();
  readonly line = input<string>();
  readonly items = input<readonly BudgetItem[]>([]);
  readonly selectedLine = input<number>();
  readonly budgetRequested = output<string>();

  protected readonly i18n = inject(I18n);

  private readonly lineItems = computed(() =>
    this.items().filter((item) => item.line === this.line()),
  );
  protected readonly hasItems = computed(() => this.lineItems().length > 0);
  protected readonly costs = computed(() => {
    const id = this.globalId() ?? '';
    return this.lineItems()
      .filter((item) => id in item.elementCosts)
      .map(({ code, description, elementCosts }) => ({
        code,
        description,
        value: this.i18n.money(elementCosts[id]),
      }));
  });

  protected readonly rows = computed(() => {
    const usedThenRefused = ({ used, issue }: CheckedQuantity) => (used ? 0 : issue ? 1 : 2);
    return [...(this.element()?.quantities ?? [])].sort(
      (a, b) => usedThenRefused(a) - usedThenRefused(b),
    );
  });
  protected readonly hasUsed = computed(() => this.rows().some((row) => row.used));
}
