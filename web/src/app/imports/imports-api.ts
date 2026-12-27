import { HttpClient, HttpEvent, HttpEventType, HttpResourceRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, distinctUntilChanged, filter, map, repeat, takeWhile } from 'rxjs';
import type { components } from '../api/contract';
import { lastCompleteEvent } from './event-stream';
import { retryWhileAway } from './retry-while-away';
import { visitorId } from './visitor-id';

export type ImportView = components['schemas']['ImportView'];
export type ImportList = components['schemas']['ImportList'];

export type UploadEvent = { sent: number } | { accepted: ImportView };

declare const API_URL: string;

const IMPORTS = `${API_URL}/api/imports`;
const RECONNECT_DELAY_MS = 1000;

@Injectable({ providedIn: 'root' })
export class ImportsApi {
  private readonly http = inject(HttpClient);
  private readonly headers = { 'X-Visitor': visitorId() };

  list(): Observable<ImportList> {
    return this.http.get<ImportList>(IMPORTS, { headers: this.headers }).pipe(retryWhileAway(5));
  }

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
        map((event) => toUploadEvent(event, gzip.size)),
        filter((event) => event !== null),
        retryWhileAway(3),
      );
  }

  follow(id: string): Observable<ImportView> {
    return this.http
      .get(`${IMPORTS}/${id}/events`, {
        headers: this.headers,
        observe: 'events',
        reportDownloadProgress: true,
        responseType: 'text',
      })
      .pipe(
        map((event) => lastCompleteEvent(receivedText(event))),
        filter((data) => data !== null),
        distinctUntilChanged(),
        map((data) => JSON.parse(data) as ImportView),
        repeat({ delay: RECONNECT_DELAY_MS }),
        retryWhileAway(Infinity),
        takeWhile((view) => !isFinished(view), true),
      );
  }

  takeoff(id: string): HttpResourceRequest {
    return { url: `${IMPORTS}/${id}/takeoff`, headers: this.headers };
  }
}

export function isFinished({ status }: ImportView): boolean {
  return status === 'Completed' || status === 'Failed';
}

function toUploadEvent(event: HttpEvent<ImportView>, size: number): UploadEvent | null {
  if (event.type === HttpEventType.UploadProgress)
    return { sent: event.loaded / (event.total ?? size) };
  if (event.type === HttpEventType.Response && event.body) return { accepted: event.body };
  return null;
}

function receivedText(event: HttpEvent<string>): string {
  if (event.type === HttpEventType.DownloadProgress && 'partialText' in event)
    return String(event.partialText ?? '');
  return event.type === HttpEventType.Response ? (event.body ?? '') : '';
}
