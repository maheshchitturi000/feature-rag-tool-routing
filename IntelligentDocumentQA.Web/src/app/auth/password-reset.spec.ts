import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthApiService } from '../core/auth-api.service';
import { ForgotPasswordComponent } from './forgot-password.component';
import { ResetPasswordComponent } from './reset-password.component';

function type(page: HTMLElement, name: string, value: string): void {
  const input = page.querySelector<HTMLInputElement>(`input[name=${name}]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

describe('ForgotPasswordComponent', () => {
  it('confirms without saying whether the account exists', async () => {
    const forgotPassword = vi.fn(() => of(undefined));
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthApiService, useValue: { forgotPassword } }],
    });
    const fixture = TestBed.createComponent(ForgotPasswordComponent);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;
    type(page, 'email', 'test@example.com');
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    expect(forgotPassword).toHaveBeenCalledWith('test@example.com');
    expect(page.querySelector('[role=status]')?.textContent).toContain('If an account exists for test@example.com');
  });
});

describe('ResetPasswordComponent', () => {
  async function open(fragment: string | null) {
    const resetPassword = vi.fn(() => of(undefined));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthApiService, useValue: { resetPassword, signOut: vi.fn() } },
        { provide: ActivatedRoute, useValue: { snapshot: { fragment } } },
      ],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(ResetPasswordComponent);
    await fixture.whenStable();
    return { fixture, page: fixture.nativeElement as HTMLElement, resetPassword, navigate };
  }

  it('sends the token only when both passwords match, then returns to sign in', async () => {
    const { fixture, page, resetPassword, navigate } = await open('token=abc-123');
    type(page, 'password', 'a new password');
    type(page, 'repeated', 'a different one');
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    expect(resetPassword).not.toHaveBeenCalled();
    expect(page.querySelector('[role=alert]')?.textContent).toContain('different');

    type(page, 'repeated', 'a new password');
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    expect(resetPassword).toHaveBeenCalledWith('abc-123', 'a new password');
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { reset: true }, replaceUrl: true });
  });

  it('explains a link without a token', async () => {
    const { page } = await open(null);
    expect(page.querySelector('form')).toBeNull();
    expect(page.querySelector('[role=alert]')?.textContent).toContain('incomplete');
  });
});
