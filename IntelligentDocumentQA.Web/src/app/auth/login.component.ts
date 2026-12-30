import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApiService } from '../core/auth-api.service';
import { httpErrorMessage } from '../core/http-error-message';
import { BrandComponent } from '../shared/brand.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [BrandComponent, FormsModule, RouterLink],
  templateUrl: './login.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent {
  email = '';
  password = '';
  readonly busy = signal(false);
  readonly error = signal('');
  readonly notice = signal('');

  constructor(
    private readonly auth: AuthApiService,
    private readonly router: Router,
    private readonly route: ActivatedRoute,
  ) {
    if (this.route.snapshot.queryParamMap.has('expired')) {
      this.error.set('Your session has expired. Sign in again.');
    }
    if (this.route.snapshot.queryParamMap.has('reset')) {
      this.notice.set('Your password was changed. Sign in with the new one.');
    }
  }

  submit(valid: boolean): void {
    if (this.busy()) return;
    if (!valid) {
      this.error.set('Enter a valid email address and your password.');
      return;
    }
    this.error.set('');
    this.notice.set('');
    this.busy.set(true);
    this.auth
      .login(this.email.trim(), this.password)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => this.router.navigateByUrl(this.route.snapshot.queryParamMap.get('returnUrl') || '/dashboard'),
        error: (error: unknown) => this.error.set(httpErrorMessage(error, 'Sign in failed.')),
      });
  }
}
