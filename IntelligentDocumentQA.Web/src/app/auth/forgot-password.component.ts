import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApiService } from '../core/auth-api.service';
import { httpErrorMessage } from '../core/http-error-message';
import { BrandComponent } from '../shared/brand.component';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [BrandComponent, FormsModule, RouterLink],
  templateUrl: './forgot-password.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForgotPasswordComponent {
  email = '';
  readonly busy = signal(false);
  readonly sent = signal(false);
  readonly error = signal('');

  constructor(private readonly auth: AuthApiService) {}

  submit(valid: boolean): void {
    if (this.busy()) return;
    if (!valid) {
      this.error.set('Enter a valid email address.');
      return;
    }
    this.error.set('');
    this.busy.set(true);
    this.email = this.email.trim();
    this.auth
      .forgotPassword(this.email)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => this.sent.set(true),
        error: (error: unknown) => this.error.set(httpErrorMessage(error, 'The reset link could not be requested.')),
      });
  }
}
