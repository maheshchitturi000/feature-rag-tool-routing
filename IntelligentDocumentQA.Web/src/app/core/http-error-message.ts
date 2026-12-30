import { HttpErrorResponse } from '@angular/common/http';

export function httpErrorMessage(
  error: unknown,
  fallback = 'Something went wrong.',
): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) {
    return 'Cannot reach a backend service. Check your connection and that the services are running.';
  }

  const body = parseBody(error.error);
  const message = body?.message;
  if (typeof message === 'string') return message;

  // ASP.NET Core model validation: { errors: { Password: ['...'] } }
  const errors = body?.errors;
  if (errors && typeof errors === 'object') {
    const messages = Object.values(errors)
      .flat()
      .filter((item): item is string => typeof item === 'string');
    if (messages.length > 0) return messages.join(' ');
  }
  return fallback;
}

/** Requests that read a streamed response receive their error body as text. */
function parseBody(body: unknown): { message?: unknown; errors?: unknown } | null {
  if (typeof body !== 'string') return body as { message?: unknown; errors?: unknown } | null;
  try {
    return JSON.parse(body);
  } catch {
    return null;
  }
}
