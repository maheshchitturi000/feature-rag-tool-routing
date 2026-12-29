import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthApiService } from '../core/auth-api.service';
import { RegisterComponent } from './register.component';

describe('RegisterComponent', () => {
  it('explains an invalid form without calling the API', async () => {
    const register = vi.fn();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthApiService, useValue: { register } }],
    });
    const fixture = TestBed.createComponent(RegisterComponent);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;
    const type = (name: string, value: string) => {
      const input = page.querySelector<HTMLInputElement>(`input[name=${name}]`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    type('fullName', 'Test User');
    type('email', 'test@example.com');
    type('password', 'short');
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    expect(register).not.toHaveBeenCalled();
    expect(page.querySelector('[role=alert]')?.textContent).toContain('10 to 128 characters');
  });
});
