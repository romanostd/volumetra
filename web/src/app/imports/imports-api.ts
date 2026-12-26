import {
  HttpClient,
  HttpErrorResponse,
  HttpEventType,
  HttpResourceRequest,
} from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  Observable,
  distinctUntilChanged,
  filter,
  map,
  repeat,
  retry,
  takeWhile,
  throwError,
  timer,
} from 'rxjs';
import type { components } from '../api/contract';
import { visitorId } from './visitor-id';

export type ImportView = components['schemas']['ImportView'];
export type ImportList = components['schemas']['ImportList'];

export type UploadEvent = { sent: number } | { accepted: ImportView };

/** Vazio em desenvolvimento, onde o proxy do Angular leva /api ao .NET. A publicação define o endereço. */
declare const API_URL: string;

const IMPORTS = `${API_URL}/api/imports`;

@Injectable({ providedIn: 'root' })
export class ImportsApi {
  private readonly http = inject(HttpClient);
  private readonly headers = { 'X-Visitor': visitorId() };

  list(): Observable<ImportList> {
    return this.http.get<ImportList>(IMPORTS, { headers: this.headers }).pipe(retryWhileAway(5));
  }

  /** Repetir é seguro: o mesmo conteúdo devolve a mesma importação. */
  upload(gzip: Blob, fileName: string): Observable<UploadEvent> {
    const form = new FormData();
    form.append('file', gzip, fileName);
    return this.http
      .post<ImportView>(IMPORTS, form, {
        headers: this.headers,
        observe: 'events',
        reportUploadProgress: true,
      })
      .pipe(
        map((event): UploadEvent | null => {
          if (event.type === HttpEventType.UploadProgress)
            return { sent: event.loaded / (event.total ?? gzip.size) };
          if (event.type === HttpEventType.Response && event.body) return { accepted: event.body };
          return null;
        }),
        filter((event) => event !== null),
        retryWhileAway(3),
      );
  }

  /** O estado salvo e, em seguida, cada mudança, até a importação terminar. */
  follow(id: string): Observable<ImportView> {
    return this.http
      .get(`${IMPORTS}/${id}/events`, {
        headers: this.headers,
        observe: 'events',
        reportDownloadProgress: true,
        responseType: 'text',
      })
      .pipe(
        map((event) => {
          if (event.type === HttpEventType.DownloadProgress && 'partialText' in event)
            return event.partialText;
          return event.type === HttpEventType.Response ? event.body : null;
        }),
        map((text) => lastEvent(text ?? '')),
        filter((data) => data !== null),
        distinctUntilChanged(),
        map((data) => JSON.parse(data) as ImportView),
        // A hospedagem corta conexões longas e pode reiniciar a API. Ao voltar, o estado salvo vem primeiro.
        repeat({ delay: 1000 }),
        retryWhileAway(Infinity),
        takeWhile((view) => !isFinished(view), true),
      );
  }

  elements(id: string): HttpResourceRequest {
    return { url: `${IMPORTS}/${id}/elements`, headers: this.headers };
  }
}

export function isFinished({ status }: ImportView): boolean {
  return status === 'Completed' || status === 'Failed';
}

/** Dados do último evento completo de uma resposta text/event-stream. */
export function lastEvent(stream: string): string | null {
  const end = stream.lastIndexOf('\n\n');
  if (end < 0) return null;
  const event = stream.slice(stream.lastIndexOf('\n\n', end - 1) + 1, end);
  const data = event
    .split('\n')
    .filter((line) => line.startsWith('data:'))
    .map((line) => line.slice(5).trimStart());
  return data.length ? data.join('\n') : null;
}

/** 0 é falta de resposta: rede fora ou a hospedagem ainda acordando a API. O 4xx é definitivo. */
function retryWhileAway<T>(count: number) {
  return retry<T>({
    count,
    delay: (error: unknown, attempt) => {
      const away =
        error instanceof HttpErrorResponse && (error.status === 0 || error.status >= 500);
      return away ? timer(Math.min(1000 * 2 ** attempt, 15_000)) : throwError(() => error);
    },
    resetOnSuccess: true,
  });
}
