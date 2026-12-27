import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { I18n } from '../i18n/i18n';
import { BudgetEditor } from './budget-editor';
import { SinapiUpload } from './sinapi-upload';

@Component({
  selector: 'app-budget-prices',
  imports: [SinapiUpload],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './budget-prices.html',
})
export class BudgetPrices {
  readonly editor = input.required<BudgetEditor>();

  protected readonly i18n = inject(I18n);
}
