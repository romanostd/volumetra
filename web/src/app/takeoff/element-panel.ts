import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { I18n } from '../i18n/i18n';
import { BudgetItem } from '../budget/budget';
import { CheckedQuantity, TakeoffElement } from './takeoff';

@Component({
  selector: 'app-element-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './element-panel.css',
  template: `
    @let text = i18n.messages().element;
    <h2>{{ text.title }}</h2>
    <div aria-live="polite">
      @if (selectedLine(); as count) {
        <p>{{ text.lineSelected(i18n.number(count)) }}</p>
      } @else if (!globalId()) {
        <p>{{ text.empty }}</p>
      } @else if (element(); as found) {
        <dl>
          <dt>{{ text.type }}</dt>
          <dd>
            {{ i18n.typeName(found.type) }} <small data-testid="type">{{ found.type }}</small>
          </dd>
          <dt>{{ text.name }}</dt>
          <dd data-testid="name">{{ found.name ?? text.noName }}</dd>
          @if (found.typeName) {
            <dt>{{ text.typeName }}</dt>
            <dd>{{ found.typeName }}</dd>
          }
          <dt>{{ text.material }}</dt>
          <dd data-testid="materials">
            @for (material of found.materials; track $index) {
              <span class="block">{{ i18n.material(material) }}</span>
            } @empty {
              {{ text.noMaterial }}
            }
          </dd>
          <dt>GlobalId</dt>
          <dd data-testid="global-id">{{ found.globalId }}</dd>
        </dl>
        @if (found.measuredInParts) {
          <p class="notice">{{ text.inParts }}</p>
        } @else if (!found.quantities.length) {
          <p class="notice missing" data-testid="no-quantity">{{ text.noQuantity }}</p>
        } @else if (!hasUsed()) {
          <p class="notice missing" data-testid="no-reliable-quantity">{{ text.noReliable }}</p>
        }
        @if (line(); as lineId) {
          <h3>{{ text.cost }}</h3>
          <ul data-testid="costs">
            @for (cost of costs(); track cost.code) {
              <li>
                <span>{{ cost.description ?? cost.code }}</span>
                <span>{{ cost.value }}</span>
              </li>
            } @empty {
              <li>{{ hasItems() ? text.noCost : text.noComposition }}</li>
            }
          </ul>
          <button type="button" (click)="budgetRequested.emit(lineId)">
            {{ text.seeBudget }}
          </button>
        }
        @if (rows().length) {
          <table data-testid="quantities">
            <caption>
              {{
                text.quantities
              }}
            </caption>
            <thead>
              <tr>
                <th scope="col">{{ text.measure }}</th>
                <th scope="col">{{ text.value }}</th>
              </tr>
            </thead>
            <tbody>
              @for (row of rows(); track $index) {
                <tr [class.used]="row.used">
                  <th scope="row">
                    {{ i18n.quantityName(row.name) }} <small>{{ row.name }}</small>
                  </th>
                  <td>
                    {{ i18n.number(row.value) }} {{ row.unit ?? text.noUnit }}
                    @if (row.used) {
                      <small class="mark">{{ text.used }}</small>
                    } @else if (row.issue) {
                      <small class="refused">{{ text.issues[row.issue] }}</small>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
          <p class="note">{{ text.asRecorded }}</p>
        }
      } @else {
        <p>{{ text.notFound }}</p>
      }
    </div>
  `,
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
