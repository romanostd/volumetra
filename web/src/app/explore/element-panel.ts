import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { BuildingElement } from '../examples/building-element';
import { I18n } from '../i18n/i18n';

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
          <dt>GlobalId</dt>
          <dd data-testid="global-id">{{ found.globalId }}</dd>
        </dl>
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
                <tr>
                  <th scope="row">
                    {{ i18n.quantityName(row.name) }} <small>{{ row.name }}</small>
                  </th>
                  <td>
                    @for (value of row.values; track $index) {
                      <span class="value">{{ value }}</span>
                    }
                    @if (row.values.length > 1) {
                      <small class="conflict">{{ text.conflicting }}</small>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
          <p class="note">{{ text.asRecorded }}</p>
        } @else {
          <p class="missing" data-testid="no-quantity">{{ text.noQuantity }}</p>
        }
      } @else {
        <p>{{ text.notFound }}</p>
      }
    </div>
  `,
})
export class ElementPanel {
  readonly globalId = input.required<string | null>();
  readonly element = input.required<BuildingElement | undefined>();

  protected readonly i18n = inject(I18n);

  /** Valores em conflito dividem a mesma linha, para nenhum parecer o certo. */
  protected readonly rows = computed(() => {
    const rows: { set: string; name: string; values: string[] }[] = [];
    for (const { set, name, value, unit, conflicting } of this.element()?.quantities ?? []) {
      const text = `${this.i18n.number(value)} ${unit ?? this.i18n.messages().element.noUnit}`;
      const same = conflicting && rows.find((row) => row.set === set && row.name === name);
      if (same) same.values.push(text);
      else rows.push({ set, name, values: [text] });
    }
    return rows;
  });
}
