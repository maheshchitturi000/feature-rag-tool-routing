import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { environment } from '../../environments/environment';
import { AuthApiService } from './auth-api.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthApiService).token();
  if (!token || !request.url.startsWith(environment.apiBaseUrl)) return next(request);

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
