import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { I18n } from '../i18n/i18n';

@Component({
  selector: 'app-confirm-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './confirm-button.html',
  styleUrl: './confirm-button.css',
})
export class ConfirmButton {
  readonly label = input.required<string>();
  readonly name = input<string>();
  readonly question = input.required<string>();
  readonly disabled = input(false);
  readonly confirmed = output();

  protected readonly i18n = inject(I18n);
  protected readonly asking = signal(false);

  protected confirm(): void {
    this.asking.set(false);
    this.confirmed.emit();
  }
}
