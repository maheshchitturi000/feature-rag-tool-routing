import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthApiService } from './auth-api.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthApiService);
  const router = inject(Router);
  const token = auth.token();
  const isApiCall = request.url.startsWith(`${environment.apiBaseUrl}/`);
  const isAuthCall = request.url.startsWith(`${environment.authApiBaseUrl}/auth/`);
  if (!token || !isApiCall || isAuthCall) return next(request);

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    catchError((error: unknown) => {
      // Several requests can fail together; only the first one for this token ends the session.
      if (error instanceof HttpErrorResponse && error.status === 401 && auth.token() === token) {
        auth.signOut();
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url, expired: true } });
      }
      return throwError(() => error);
    }),
  );
};
