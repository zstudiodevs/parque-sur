import { Component, computed, inject, input, signal } from '@angular/core';
import { form, FormField, FormRoot, maxLength, required, validate } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { toAuthError } from '../../utils/auth-errors';
import { PASSWORD_RULES, USER_LIMITS as L } from '../../utils/validation';

interface ResetModel {
  newPassword: string;
  confirmPassword: string;
}

/**
 * Destino del enlace del email (`/reset-password?token=…`): elige la contraseña nueva. La API cierra todas las
 * sesiones, así que después se entra de nuevo desde el login.
 */
@Component({
  selector: 'app-reset-password',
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
  templateUrl: './reset-password.html',
  styleUrl: '../auth-form.scss',
})
export class ResetPassword {
  private readonly authService = inject(AuthService);

  /** Query param `token` del enlace. */
  readonly token = input<string>();

  protected readonly model = signal<ResetModel>({ newPassword: '', confirmPassword: '' });
  protected readonly error = signal<string | null>(null);
  protected readonly showPassword = signal(false);
  protected readonly done = signal(false);
  /** El enlace venció o ya se usó (lo dice la API): solo queda pedir otro. */
  protected readonly linkRejected = signal(false);
  protected readonly invalidLink = computed(() => !this.token() || this.linkRejected());

  protected readonly passwordChecks = computed(() => {
    const password = this.model().newPassword;
    return PASSWORD_RULES.map((rule) => ({ ...rule, ok: rule.test(password) }));
  });

  protected readonly resetForm = form(
    this.model,
    (path) => {
      required(path.newPassword, { message: 'Elige una contraseña' });
      maxLength(path.newPassword, L.password.max, {
        message: `Máximo ${L.password.max} caracteres`,
      });
      validate(path.newPassword, ({ value }) =>
        value() && PASSWORD_RULES.some((rule) => !rule.test(value()))
          ? { kind: 'passwordRules', message: 'La contraseña no cumple los requisitos' }
          : null,
      );
      required(path.confirmPassword, { message: 'Repite la contraseña' });
      validate(path.confirmPassword, ({ value, valueOf }) =>
        value() && value() !== valueOf(path.newPassword)
          ? { kind: 'passwordMismatch', message: 'Las contraseñas no coinciden' }
          : null,
      );
    },
    {
      submission: {
        action: async () => {
          this.error.set(null);
          try {
            await firstValueFrom(
              this.authService.resetPassword({
                token: this.token() ?? '',
                newPassword: this.model().newPassword,
              }),
            );
            this.done.set(true);
          } catch (error) {
            const authError = toAuthError(error, 'resetPassword');
            if (authError.invalidLink) this.linkRejected.set(true);
            else this.error.set(authError.message);
          }
          return undefined;
        },
        onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
      },
    },
  );

  protected readonly submitting = computed(() => this.resetForm().submitting());
}
