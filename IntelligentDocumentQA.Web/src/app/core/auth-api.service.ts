import { HttpClient } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthResponse, AuthUser } from './api.models';

const tokenStorageKey = 'rag-access-token';
const userStorageKey = 'rag-auth-user';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly accessToken = signal(this.readStorage(tokenStorageKey));
  readonly user = signal<AuthUser | null>(this.readUser());
  readonly isAuthenticated = computed(() => this.accessToken().length > 0);

  constructor(private readonly http: HttpClient) {}

  token(): string {
    return this.accessToken();
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${environment.authApiBaseUrl}/auth/login`, { email, password })
      .pipe(tap((response) => this.saveSession(response)));
  }

  register(fullName: string, email: string, password: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${environment.authApiBaseUrl}/auth/register`, { fullName, email, password })
      .pipe(tap((response) => this.saveSession(response)));
  }

  forgotPassword(email: string): Observable<unknown> {
    return this.http.post(`${environment.authApiBaseUrl}/auth/forgot-password`, { email });
  }

  resetPassword(token: string, password: string): Observable<unknown> {
    return this.http.post(`${environment.authApiBaseUrl}/auth/reset-password`, { token, password });
  }

  signOut(): void {
    sessionStorage.removeItem(tokenStorageKey);
    sessionStorage.removeItem(userStorageKey);
    sessionStorage.removeItem('rag-user-name');
    this.accessToken.set('');
    this.user.set(null);
  }

  private saveSession(response: AuthResponse): void {
    sessionStorage.setItem(tokenStorageKey, response.accessToken);
    sessionStorage.setItem(userStorageKey, JSON.stringify(response.user));
    this.accessToken.set(response.accessToken);
    this.user.set(response.user);
  }

  private readStorage(key: string): string {
    try {
      return sessionStorage.getItem(key) ?? '';
    } catch {
      return '';
    }
  }

  private readUser(): AuthUser | null {
    try {
      const stored = sessionStorage.getItem(userStorageKey);
      if (stored) return JSON.parse(stored) as AuthUser;
      const name = sessionStorage.getItem('rag-user-name');
      return name ? { userId: '', email: '', fullName: name } : null;
    } catch {
      return null;
    }
  }
}
