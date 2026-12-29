import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { environment } from '../../environments/environment';
import { AuthApiService } from './auth-api.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  const documents = `${environment.apiBaseUrl}/documents`;

  function setup() {
    sessionStorage.setItem('rag-access-token', 'token');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    return {
      navigate,
      http: TestBed.inject(HttpClient),
      backend: TestBed.inject(HttpTestingController),
      auth: TestBed.inject(AuthApiService),
    };
  }

  afterEach(() => sessionStorage.clear());

  it('ends the session once when several requests return 401', () => {
    const { http, backend, auth, navigate } = setup();
    const failed = vi.fn();
    http.get(documents).subscribe({ error: failed });
    http.get(documents).subscribe({ error: failed });
    for (const request of backend.match(documents)) {
      expect(request.request.headers.get('Authorization')).toBe('Bearer token');
      request.flush(null, { status: 401, statusText: 'Unauthorized' });
    }
    expect(failed).toHaveBeenCalledTimes(2);
    expect(auth.isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledTimes(1);
  });

  it('keeps the session on other errors', () => {
    const { http, backend, auth, navigate } = setup();
    http.get(documents).subscribe({ error: () => undefined });
    backend.expectOne(documents).flush(null, { status: 503, statusText: 'Unavailable' });
    expect(auth.isAuthenticated()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });
});
