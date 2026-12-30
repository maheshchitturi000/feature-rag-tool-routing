import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApiService } from '../core/auth-api.service';
import { httpErrorMessage } from '../core/http-error-message';
import { BrandComponent } from '../shared/brand.component';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [BrandComponent, FormsModule, RouterLink],
  templateUrl: './register.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegisterComponent {
  fullName = '';
  email = '';
  password = '';
  readonly busy = signal(false);
  readonly error = signal('');

  constructor(private readonly auth: AuthApiService, private readonly router: Router) {}

  submit(valid: boolean): void {
    if (this.busy()) return;
    if (!valid) {
      this.error.set('Enter your name, a valid email address, and a password of 10 to 128 characters.');
      return;
    }
    this.error.set('');
    this.busy.set(true);
    this.auth
      .register(this.fullName.trim(), this.email.trim(), this.password)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => this.router.navigateByUrl('/dashboard'),
        error: (error: unknown) => this.error.set(httpErrorMessage(error, 'Account creation failed.')),
      });
  }
}
