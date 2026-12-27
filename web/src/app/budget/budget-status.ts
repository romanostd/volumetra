import { HttpResourceRef } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { I18n } from '../i18n/i18n';
import { Budget } from './budget';

@Component({
  selector: 'app-budget-status',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './budget-status.html',
})
export class BudgetStatus {
  readonly budget = input.required<HttpResourceRef<Budget | undefined>>();

  protected readonly i18n = inject(I18n);
}
