import { HttpErrorResponse } from '@angular/common/http';

export function httpErrorMessage(
  error: unknown,
  fallback = 'Something went wrong.',
): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) {
    return 'Cannot reach a backend service. Check your connection and that the services are running.';
  }

  const message = error.error?.message;
  if (typeof message === 'string') return message;

  // ASP.NET Core model validation: { errors: { Password: ['...'] } }
  const errors: unknown = error.error?.errors;
  if (errors && typeof errors === 'object') {
    const messages = Object.values(errors)
      .flat()
      .filter((item): item is string => typeof item === 'string');
    if (messages.length > 0) return messages.join(' ');
  }
  return fallback;
}