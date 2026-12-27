import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { I18n } from '../../i18n/i18n';
import { ViewerTools } from './viewer-tools';

@Component({
  selector: 'app-viewer-toolbar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './viewer-toolbar.html',
  styleUrl: './viewer-toolbar.css',
})
export class ViewerToolbar {
  readonly canSelectSimilar = input.required<boolean>();
  readonly selectSimilar = output();
  readonly resetView = output();

  protected readonly i18n = inject(I18n);
  protected readonly tools = inject(ViewerTools);
}
