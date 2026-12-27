import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormField, form } from '@angular/forms/signals';
import { finalize } from 'rxjs';
import { I18n } from '../i18n/i18n';
import { SinapiBasis } from './budget';
import { BudgetsApi } from './budgets-api';

const SINAPI_PAGE =
  'https://www.caixa.gov.br/poder-publico/modernizacao-gestao/sinapi/Paginas/default.aspx';
const STATES =
  'AC AL AM AP BA CE DF ES GO MA MG MS MT PA PB PE PI PR RJ RN RO RR RS SC SE SP TO'.split(' ');
const BASES: readonly SinapiBasis[] = ['WithoutRelief', 'WithRelief', 'WithoutCharges'];

@Component({
  selector: 'app-sinapi-upload',
  imports: [FormField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './sinapi-upload.css',
  templateUrl: './sinapi-upload.html',
})
export class SinapiUpload {
  readonly loaded = output<string>();

  protected readonly i18n = inject(I18n);
  protected readonly page = SINAPI_PAGE;
  protected readonly states = STATES;
  protected readonly bases = BASES;
  protected readonly file = signal<File | undefined>(undefined);
  protected readonly fields = form(
    signal<{ state: string; basis: SinapiBasis }>({ state: 'SP', basis: 'WithoutRelief' }),
  );
  protected readonly sending = signal(false);
  protected readonly failure = signal<string | undefined>(undefined);
  private readonly api = inject(BudgetsApi);
  private readonly destroyed = inject(DestroyRef);

  protected send(event: Event): void {
    event.preventDefault();
    const file = this.file();
    if (!file) return;
    this.sending.set(true);
    this.failure.set(undefined);
    const { state, basis } = this.fields().value();
    this.api
      .uploadSinapi(file, state, basis)
      .pipe(
        takeUntilDestroyed(this.destroyed),
        finalize(() => this.sending.set(false)),
      )
      .subscribe({
        next: ({ id }) => this.loaded.emit(id),
        error: (error: HttpErrorResponse) =>
          this.failure.set(
            error.status === 413
              ? 'too-large'
              : ((error.error as { code?: string } | null)?.code ?? 'unavailable'),
          ),
      });
  }
}
