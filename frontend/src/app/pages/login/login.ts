import { Component, computed, inject, input, signal } from '@angular/core';
import { email, form, FormField, FormRoot, required } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { LoginRequest } from '../../types/auth.type';
import { toAuthError } from '../../utils/auth-errors';

@Component({
  selector: 'app-login',
  imports: [
    FormField,
    FormRoot,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './login.html',
  styleUrl: '../auth-form.scss',
})
export class Login {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  /** Query param `returnUrl` (lo añade el authGuard). */
  readonly returnUrl = input<string>();

  protected readonly model = signal<LoginRequest>({ email: '', password: '' });
  protected readonly error = signal<string | null>(null);
  protected readonly showPassword = signal(false);

  protected readonly loginForm = form(
    this.model,
    (path) => {
      required(path.email, { message: 'Introduce tu email' });
      email(path.email, { message: 'Introduce un email válido' });
      required(path.password, { message: 'Introduce tu contraseña' });
    },
    {
      submission: {
        action: async () => {
          this.error.set(null);
          try {
            await firstValueFrom(this.authService.login(this.model()));
            await this.router.navigateByUrl(this.safeReturnUrl());
          } catch (error) {
            this.error.set(toAuthError(error, 'login').message);
          }
          return undefined;
        },
        onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
      },
    },
  );

  protected readonly submitting = computed(() => this.loginForm().submitting());

  /** Solo rutas internas, para evitar redirecciones abiertas. */
  private safeReturnUrl(): string {
    const url = this.returnUrl();
    return url?.startsWith('/') && !url.startsWith('//') ? url : '/';
  }
}
