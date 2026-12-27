import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { I18n } from '../../i18n/i18n';
import { measure } from './measurement';
import { ViewerTools } from './viewer-tools';

@Component({
  selector: 'app-measurement-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './measurement-panel.html',
  styleUrl: './measurement-panel.css',
})
export class MeasurementPanel {
  protected readonly i18n = inject(I18n);
  protected readonly tools = inject(ViewerTools);
  protected readonly distances = computed(() =>
    this.tools.measurements().map((measurement) => {
      const { total, horizontal, vertical } = measure(measurement);
      return {
        total: this.i18n.meters(total),
        horizontal: this.i18n.meters(horizontal),
        vertical: this.i18n.meters(vertical),
      };
    }),
  );
}
