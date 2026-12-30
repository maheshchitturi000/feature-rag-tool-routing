import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApiService } from '../core/auth-api.service';
import { httpErrorMessage } from '../core/http-error-message';
import { BrandComponent } from '../shared/brand.component';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [BrandComponent, FormsModule, RouterLink],
  templateUrl: './reset-password.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResetPasswordComponent {
  password = '';
  repeated = '';
  readonly token: string;
  readonly busy = signal(false);
  readonly error = signal('');

  constructor(
    private readonly auth: AuthApiService,
    private readonly router: Router,
    route: ActivatedRoute,
  ) {
    this.token = new URLSearchParams(route.snapshot.fragment ?? '').get('token') ?? '';
  }

  submit(valid: boolean): void {
    if (this.busy()) return;
    if (!valid) {
      this.error.set('Enter a password of 10 to 128 characters in both boxes.');
      return;
    }
    if (this.password !== this.repeated) {
      this.error.set('The two passwords are different.');
      return;
    }
    this.error.set('');
    this.busy.set(true);
    this.auth
      .resetPassword(this.token, this.password)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          this.auth.signOut();
          void this.router.navigate(['/login'], { queryParams: { reset: true }, replaceUrl: true });
        },
        error: (error: unknown) => this.error.set(httpErrorMessage(error, 'The password could not be changed.')),
      });
  }
}
