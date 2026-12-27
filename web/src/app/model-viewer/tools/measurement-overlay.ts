import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { I18n } from '../../i18n/i18n';
import { Point3, measure } from './measurement';
import { ViewerTools } from './viewer-tools';

export interface ScreenPoint {
  readonly x: number;
  readonly y: number;
}

export type Projection = (point: Point3) => ScreenPoint | null;

@Component({
  selector: 'app-measurement-overlay',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './measurement-overlay.html',
  styleUrl: './measurement-overlay.css',
})
export class MeasurementOverlay {
  readonly projection = input.required<Projection>();

  protected readonly tools = inject(ViewerTools);
  private readonly i18n = inject(I18n);

  protected readonly pending = computed(() => {
    const point = this.tools.pendingPoint();
    return point && this.projection()(point);
  });

  protected readonly lines = computed(() =>
    this.tools.measurements().flatMap((measurement) => {
      const start = this.projection()(measurement.start);
      const end = this.projection()(measurement.end);
      if (!start || !end) return [];
      return {
        start,
        end,
        middle: { x: (start.x + end.x) / 2, y: (start.y + end.y) / 2 },
        label: this.i18n.meters(measure(measurement).total),
      };
    }),
  );
}
