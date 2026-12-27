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
  fileName?: string;
}

export interface SampleFile {
  url: string;
  name: string;
}

export interface UploadPosition {
  current: number;
  total: number;
  fileName: string;
}

@Injectable()
export class IfcUploader {
  private readonly api = inject(ImportsApi);
  private readonly localModels = inject(LocalModels);
  private readonly destroyRef = inject(DestroyRef);

  private readonly currentStep = signal<UploadStep | null>(null);
  private readonly sentFraction = signal(0);
  private readonly currentProblem = signal<UploadProblem | null>(null);
  private readonly currentPosition = signal<UploadPosition | null>(null);
  readonly step = this.currentStep.asReadonly();
  readonly sent = this.sentFraction.asReadonly();
  readonly problem = this.currentProblem.asReadonly();
  readonly position = this.currentPosition.asReadonly();

  async uploadSamples(samples: readonly SampleFile[], maxBytes?: number): Promise<ImportView[]> {
    if (this.currentStep()) return [];
    this.currentProblem.set(null);
    try {
      return await this.uploadAll(await Promise.all(samples.map(download)), maxBytes);
    } catch {
      this.currentProblem.set({ code: 'unavailable' });
      return [];
    }
  }

  async uploadAll(files: readonly File[], maxBytes?: number): Promise<ImportView[]> {
    if (this.currentStep()) return [];
    const sent = new Map<string, ImportView>();
    try {
      for (const [index, file] of files.entries()) {
        this.currentPosition.set({ current: index + 1, total: files.length, fileName: file.name });
        const accepted = await this.upload(file, maxBytes);
        if (!accepted) return [];
        sent.set(accepted.id, accepted);
      }
      return [...sent.values()];
    } finally {
      this.currentPosition.set(null);
    }
  }

  private async upload(file: File, maxBytes?: number): Promise<ImportView | null> {
    this.currentProblem.set(null);
    this.currentStep.set('compressing');
    try {
      const problem = await checkIfc(file, maxBytes);
      if (problem) {
        this.currentProblem.set({ code: problem, fileName: file.name });
        return null;
      }
      const accepted = await this.send(await gzip(file), file.name);
      if (!accepted) return null;
      await this.localModels.save(accepted.id, file, accepted.expiresAt);
      return accepted;
    } catch (error) {
      this.currentProblem.set({ ...problemOf(error), fileName: file.name });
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

async function download({ url, name }: SampleFile): Promise<File> {
  const response = await fetch(url);
  if (!response.ok) throw new Error(`HTTP ${response.status}`);
  return new File([await response.blob()], name);
}

function problemOf(error: unknown): UploadProblem {
  if (!(error instanceof HttpErrorResponse)) return { code: 'unavailable' };
  if (error.status === 413) return { code: 'too-large' };
  const problem = error.error as Partial<UploadProblem> | null;
  return { code: problem?.code ?? 'unavailable', line: problem?.line };
}
