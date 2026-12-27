import { HttpErrorResponse } from '@angular/common/http';
import { MonoTypeOperatorFunction, retry, throwError, timer } from 'rxjs';

const LONGEST_WAIT_MS = 15_000;

export function retryWhileAway<T>(count: number): MonoTypeOperatorFunction<T> {
  return retry<T>({
    count,
    delay: (error: unknown, attempt) =>
      isServerAway(error)
        ? timer(Math.min(1000 * 2 ** attempt, LONGEST_WAIT_MS))
        : throwError(() => error),
    resetOnSuccess: true,
  });
}

function isServerAway(error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse)) return false;
  const gotNoAnswer = error.status === 0;
  return gotNoAnswer || error.status >= 500;
}
