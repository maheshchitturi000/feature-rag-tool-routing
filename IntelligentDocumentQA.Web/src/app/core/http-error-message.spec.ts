import { HttpErrorResponse } from '@angular/common/http';
import { httpErrorMessage } from './http-error-message';

describe('httpErrorMessage', () => {
  it('shows ASP.NET Core validation errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { Password: ['Password is too short.'], Email: ['Email is invalid.'] } },
    });
    expect(httpErrorMessage(error, 'fallback')).toBe('Password is too short. Email is invalid.');
  });

  it('uses the fallback when the response has no detail', () => {
    expect(httpErrorMessage(new HttpErrorResponse({ status: 500 }), 'fallback')).toBe('fallback');
  });
});
