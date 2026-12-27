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
  readonly element = input.required<TakeoffElement | undefined>();

  /** Linha do orçamento a que o elemento pertence. Sem orçamento carregado, não há o que mostrar. */
  readonly line = input<string>();
  readonly items = input<readonly BudgetItem[]>([]);
  /** Quantos elementos tem a linha escolhida, quando a escolha é uma linha e não um elemento. */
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

  /** Primeiro o que entra nos totais, depois o que foi recusado e por fim o que só é mostrado. */
  protected readonly rows = computed(() => {
    const order = ({ used, issue }: CheckedQuantity) => (used ? 0 : issue ? 1 : 2);
    return [...(this.element()?.quantities ?? [])].sort((a, b) => order(a) - order(b));
  });
  protected readonly hasUsed = computed(() => this.rows().some((row) => row.used));
}
