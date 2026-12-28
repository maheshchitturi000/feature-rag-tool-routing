import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApiService } from '../core/auth-api.service';
import { httpErrorMessage } from '../core/http-error-message';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './login.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent {
  email = '';
  password = '';
  readonly busy = signal(false);
  readonly error = signal('');

  constructor(
    private readonly auth: AuthApiService,
    private readonly router: Router,
    private readonly route: ActivatedRoute,
  ) {}

  submit(): void {
    if (this.busy()) return;
    this.error.set('');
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
