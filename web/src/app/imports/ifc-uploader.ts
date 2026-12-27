import { HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { lastValueFrom, tap } from 'rxjs';
import { ImportView, ImportsApi } from './imports-api';
import { LocalModels } from './local-models';
import { checkIfc, gzip } from './prepare-ifc';

export type UploadStep = 'compressing' | 'sending' | 'checking';

export interface UploadProblem {
  code: string;
  line?: number;
}

@Injectable()
export class IfcUploader {
  private readonly api = inject(ImportsApi);
  private readonly localModels = inject(LocalModels);
  private readonly destroyRef = inject(DestroyRef);

  private readonly currentStep = signal<UploadStep | null>(null);
  private readonly sentFraction = signal(0);
  private readonly currentProblem = signal<UploadProblem | null>(null);
  readonly step = this.currentStep.asReadonly();
  readonly sent = this.sentFraction.asReadonly();
  readonly problem = this.currentProblem.asReadonly();

  async uploadSample(url: string, fileName: string, maxBytes?: number): Promise<string | null> {
    this.currentProblem.set(null);
    try {
      const response = await fetch(url);
      if (!response.ok) throw new Error(`HTTP ${response.status}`);
      return await this.upload(new File([await response.blob()], fileName), maxBytes);
    } catch {
      this.currentProblem.set({ code: 'unavailable' });
      return null;
    }
  }

  async upload(file: File, maxBytes?: number): Promise<string | null> {
    if (this.currentStep()) return null;
    this.currentProblem.set(null);
    this.currentStep.set('compressing');
    try {
      const problem = await checkIfc(file, maxBytes);
      if (problem) {
        this.currentProblem.set({ code: problem });
        return null;
      }
      const accepted = await this.send(await gzip(file), file.name);
      if (!accepted) return null;
      await this.localModels.save(accepted.id, file, accepted.expiresAt);
      return accepted.id;
    } catch (error) {
      this.currentProblem.set(problemOf(error));
      return null;
    } finally {
      this.currentStep.set(null);
    }
  }

  private async send(compressed: Blob, fileName: string): Promise<ImportView | null> {
    this.sentFraction.set(0);
    this.currentStep.set('sending');
    const last = await lastValueFrom(
      this.api.upload(compressed, fileName).pipe(
        tap((event) => {
          if (!('sent' in event)) return;
          this.sentFraction.set(event.sent);
          this.currentStep.set(event.sent < 1 ? 'sending' : 'checking');
        }),
        takeUntilDestroyed(this.destroyRef),
      ),
      { defaultValue: null },
    );
    return last && 'accepted' in last ? last.accepted : null;
  }
}

function problemOf(error: unknown): UploadProblem {
  if (!(error instanceof HttpErrorResponse)) return { code: 'unavailable' };
  if (error.status === 413) return { code: 'too-large' };
  const problem = error.error as Partial<UploadProblem> | null;
  return { code: problem?.code ?? 'unavailable', line: problem?.line };
}
