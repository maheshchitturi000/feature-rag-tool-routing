import { HttpErrorResponse } from '@angular/common/http';

export function httpErrorMessage(
  error: unknown,
  fallback = 'Something went wrong.',
): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) {
    return 'Cannot reach a backend service. Check that the API (port 5081) and Authentication service (port 5084) are running.';
  }

  const message = error.error?.message;
  return typeof message === 'string' ? message : fallback;
}