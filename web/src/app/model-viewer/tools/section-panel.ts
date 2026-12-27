import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { I18n } from '../../i18n/i18n';
import type { Point } from '../viewer-model';
import { SectionAxis } from './section';
import { ViewerTools } from './viewer-tools';

const AXES: readonly SectionAxis[] = ['y', 'x', 'z'];

@Component({
  selector: 'app-section-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-panel.html',
  styleUrl: './section-panel.css',
})
export class SectionPanel {
  readonly size = input.required<Point>();

  protected readonly i18n = inject(I18n);
  protected readonly tools = inject(ViewerTools);
  protected readonly axes = AXES;
  protected readonly distance = computed(() => {
    const section = this.tools.section();
    if (!section) return '';
    const [x, y, z] = this.size();
    return this.i18n.meters({ x, y, z }[section.axis] * section.position);
  });

  protected move(event: Event): void {
    this.tools.changeSection({ position: (event.target as HTMLInputElement).valueAsNumber });
  }
}
