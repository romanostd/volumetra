import { HttpDownloadProgressEvent, HttpEventType, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ImportView, ImportsApi, lastEvent } from './imports-api';

const EVENTS = '/api/imports/a/events';

function sse(...views: Partial<ImportView>[]): string {
  return views.map((view) => `data: ${JSON.stringify(view)}\n\n`).join('');
}

describe('lastEvent', () => {
  it('ignores an event that is still arriving', () => {
    expect(lastEvent('')).toBeNull();
    expect(lastEvent('data: {"a"')).toBeNull();
    expect(lastEvent('data: 1\n\nid: 2\ndata: 2\n\ndata: 3')).toBe('2');
  });
});

describe('ImportsApi', () => {
  let api: ImportsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(ImportsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => vi.useRealTimers());

  function partial(text: string): HttpDownloadProgressEvent {
    return { type: HttpEventType.DownloadProgress, loaded: text.length, partialText: text };
  }

  it('shows each change as it arrives and stops when the import finishes', () => {
    const seen: string[] = [];
    let completed = false;
    api.follow('a').subscribe({
      next: (view) => seen.push(`${view.status} ${view.progress}`),
      complete: () => (completed = true),
    });
    const request = http.expectOne(EVENTS);
    const reading = { status: 'Processing', progress: 40 } as const;
    request.event(partial(sse(reading)));
    request.event(partial(sse(reading)));
    request.event(partial(sse(reading, { status: 'Completed', progress: 0 })));

    expect(seen).toEqual(['Processing 40', 'Completed 0']);
    expect(completed).toBe(true);
  });

  it('reconnects when the connection drops or closes before the end', () => {
    const seen: string[] = [];
    api.follow('a').subscribe((view) => seen.push(view.status));

    http.expectOne(EVENTS).flush(sse({ status: 'Queued' }));
    vi.advanceTimersByTime(1000);
    http.expectOne(EVENTS).error(new ProgressEvent('error'));
    vi.advanceTimersByTime(2000);
    http.expectOne(EVENTS).flush(sse({ status: 'Completed' }));

    expect(seen).toEqual(['Queued', 'Completed']);
    vi.advanceTimersByTime(60_000);
    http.verify();
  });

  it('does not insist when the import does not exist', () => {
    let status = 0;
    api.follow('a').subscribe({ error: (error) => (status = error.status) });

    http.expectOne(EVENTS).flush('', { status: 404, statusText: 'Not Found' });
    vi.advanceTimersByTime(60_000);

    expect(status).toBe(404);
    http.verify();
  });

  it('identifies the visitor with the same number in every request', () => {
    api.list().subscribe();
    api.follow('a').subscribe();

    const visitors = [http.expectOne('/api/imports'), http.expectOne(EVENTS)].map((sent) =>
      sent.request.headers.get('X-Visitor'),
    );
    expect(visitors[0]).toMatch(/^[0-9a-f-]{36}$/);
    expect(visitors[1]).toBe(visitors[0]);
  });
});
