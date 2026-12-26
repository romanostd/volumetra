import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { I18n } from '../i18n/i18n';
import { CheckedQuantity, TakeoffElement } from './takeoff';

@Component({
  selector: 'app-element-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './element-panel.css',
  template: `
    @let text = i18n.messages().element;
    <h2>{{ text.title }}</h2>
    <div aria-live="polite">
      @if (!globalId()) {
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

  protected readonly i18n = inject(I18n);

  /** Primeiro o que entra nos totais, depois o que foi recusado e por fim o que só é mostrado. */
  protected readonly rows = computed(() => {
    const order = ({ used, issue }: CheckedQuantity) => (used ? 0 : issue ? 1 : 2);
    return [...(this.element()?.quantities ?? [])].sort((a, b) => order(a) - order(b));
  });
  protected readonly hasUsed = computed(() => this.rows().some((row) => row.used));
}
