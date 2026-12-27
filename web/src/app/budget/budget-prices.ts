import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { I18n } from '../i18n/i18n';
import { BudgetEditor } from './budget-editor';
import {
  PriceTableField,
  PriceTableGroup,
  closestIn,
  groupKey,
  groupPriceTables,
  optionsOf,
} from './price-tables';
import { SinapiUpload } from './sinapi-upload';

@Component({
  selector: 'app-budget-prices',
  imports: [SinapiUpload],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './budget-prices.css',
  templateUrl: './budget-prices.html',
})
export class BudgetPrices {
  readonly editor = input.required<BudgetEditor>();

  protected readonly i18n = inject(I18n);
  protected readonly used = computed(() => this.editor().current()?.reference);
  protected readonly groups = computed(() => {
    const { references } = this.editor();
    return groupPriceTables(references.hasValue() ? references.value() : []);
  });
  protected readonly group = computed(() => {
    const used = this.used();
    return used && this.groups().find(({ key }) => key === groupKey(used));
  });
  protected readonly fields = computed(() => {
    const group = this.group();
    const fields: PriceTableField[] = ['state', 'basis'];
    return group
      ? fields
          .map((field) => ({ field, options: optionsOf(group, field) }))
          .filter(({ options }) => options.length > 1)
      : [];
  });

  protected changeTable(key: string): void {
    this.use(
      this.groups().find((group) => group.key === key),
      {},
    );
  }

  protected change(field: PriceTableField, value: string): void {
    this.use(this.group(), { [field]: value });
  }

  private use(
    group: PriceTableGroup | undefined,
    change: Partial<Record<PriceTableField, string>>,
  ): void {
    if (group) this.editor().changeReference(closestIn(group, { ...this.used(), ...change }).id);
  }
}
