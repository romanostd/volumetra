import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  resource,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { I18n } from '../i18n/i18n';
import { browserCode } from '../imports/visitor-id';
import { PublishedMonth } from './budget';
import { BudgetsApi } from './budgets-api';

@Component({
  selector: 'app-sinapi-publication',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrls: ['./sinapi-upload.css', './sinapi-publication.css'],
  templateUrl: './sinapi-publication.html',
})
export class SinapiPublication {
  protected readonly i18n = inject(I18n);
  protected readonly month = lastMonth(new Date());
  protected readonly address = `https://www.caixa.gov.br/Downloads/sinapi-relatorios-mensais/SINAPI-${this.month}-formato-xlsx.zip`;
  protected readonly code = resource({ loader: () => browserCode() });
  protected readonly file = signal<File | undefined>(undefined);
  protected readonly sending = signal(false);
  protected readonly published = signal<PublishedMonth | undefined>(undefined);
  protected readonly failure = signal<string | undefined>(undefined);
  private readonly api = inject(BudgetsApi);
  private readonly destroyed = inject(DestroyRef);

  protected publish(event: Event): void {
    event.preventDefault();
    const file = this.file();
    if (!file || this.sending()) return;
    this.sending.set(true);
    this.failure.set(undefined);
    this.published.set(undefined);
    this.api
      .publishSinapi(file)
      .pipe(
        takeUntilDestroyed(this.destroyed),
        finalize(() => this.sending.set(false)),
      )
      .subscribe({
        next: (month) => this.published.set(month),
        error: ({ status, error }: HttpErrorResponse) =>
          this.failure.set(status === 413 ? 'too-large' : (error?.code ?? 'unavailable')),
      });
  }
}

function lastMonth(today: Date): string {
  const first = new Date(Date.UTC(today.getFullYear(), today.getMonth() - 1, 1));
  return first.toISOString().slice(0, 7);
}
