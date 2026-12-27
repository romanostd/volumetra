import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { lastValueFrom, tap } from 'rxjs';
import { I18n } from '../i18n/i18n';
import { ImportView, ImportsApi } from './imports-api';
import { LocalModels } from './local-models';
import { checkIfc, gzip } from './prepare-ifc';

type Step = 'compressing' | 'sending' | 'checking';

@Component({
  selector: 'app-upload',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './upload.html',
  styleUrl: './upload.css',
})
export class Upload {
  protected readonly i18n = inject(I18n);
  private readonly api = inject(ImportsApi);
  private readonly localModels = inject(LocalModels);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  /** Pedida ao abrir a página: enquanto a pessoa escolhe o arquivo, a API já acorda. */
  protected readonly list = rxResource({ stream: () => this.api.list() });
  protected readonly imports = computed(() =>
    this.list.hasValue() ? this.list.value().imports : [],
  );

  protected readonly dragging = signal(false);
  protected readonly step = signal<Step | null>(null);
  protected readonly sent = signal(0);
  private readonly error = signal<{ code: string; line?: number } | null>(null);
  protected readonly problem = computed(() => {
    const error = this.error();
    const { errors, malformed } = this.i18n.messages().upload;
    if (!error) return null;
    if (error.line) return malformed(this.i18n.number(error.line));
    return errors[error.code] ?? errors['unavailable'];
  });

  constructor() {
    void this.localModels.prune();
  }

  protected drop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    void this.send(event.dataTransfer?.files[0]);
  }

  protected async sendSample(): Promise<void> {
    this.error.set(null);
    try {
      const response = await fetch('sample.ifc');
      if (!response.ok) throw new Error(`HTTP ${response.status}`);
      await this.send(new File([await response.blob()], 'casa-exemplo.ifc'));
    } catch {
      this.error.set({ code: 'unavailable' });
    }
  }

  protected async send(file: File | undefined): Promise<void> {
    if (!file || this.step()) return;
    this.error.set(null);
    this.step.set('compressing');
    try {
      const limit = this.list.hasValue() ? this.list.value().limits.maxFileBytes : undefined;
      const problem = await checkIfc(file, limit);
      if (problem) {
        this.error.set({ code: problem });
        return;
      }
      const accepted = await this.upload(await gzip(file), file.name);
      if (!accepted) return;
      await this.localModels.save(accepted.id, file, accepted.expiresAt);
      await this.router.navigate(['/models', accepted.id]);
    } catch (error) {
      this.error.set(reasonOf(error));
    } finally {
      this.step.set(null);
    }
  }

  /** @returns null se a pessoa saiu da página antes do fim. */
  private async upload(compressed: Blob, fileName: string): Promise<ImportView | null> {
    this.sent.set(0);
    this.step.set('sending');
    const last = await lastValueFrom(
      this.api.upload(compressed, fileName).pipe(
        tap((event) => {
          if (!('sent' in event)) return;
          this.sent.set(event.sent);
          this.step.set(event.sent < 1 ? 'sending' : 'checking');
        }),
        takeUntilDestroyed(this.destroyRef),
      ),
      { defaultValue: null },
    );
    return last && 'accepted' in last ? last.accepted : null;
  }
}

function reasonOf(error: unknown): { code: string; line?: number } {
  if (!(error instanceof HttpErrorResponse)) return { code: 'unavailable' };
  if (error.status === 413) return { code: 'too-large' };
  const problem = error.error as { code?: string; line?: number } | null;
  return { code: problem?.code ?? 'unavailable', line: problem?.line };
}
