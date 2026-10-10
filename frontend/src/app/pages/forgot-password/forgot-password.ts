import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { email, form, FormField, FormRoot, required } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { ForgotPasswordRequest } from '../../types/auth.type';
import { toAuthError } from '../../utils/auth-errors';

/**
 * "¿Olvidaste tu contraseña?": pide el email con el enlace para elegir una nueva. La respuesta es la misma exista o no
 * la cuenta, así que la pantalla tampoco lo dice.
 */
@Component({
  selector: 'app-forgot-password',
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
  templateUrl: './forgot-password.html',
  styleUrl: '../auth-form.scss',
})
export class ForgotPassword {
  private readonly authService = inject(AuthService);

  /** Query param `email`: el que ya se había escrito en el login. */
  readonly email = input<string>();

  protected readonly model = linkedSignal<ForgotPasswordRequest>(() => ({
    email: this.email() ?? '',
  }));
  protected readonly error = signal<string | null>(null);
  /** Email al que se mandó el enlace (pantalla de confirmación). */
  protected readonly sentTo = signal<string | null>(null);

  protected readonly forgotForm = form(
    this.model,
    (path) => {
      required(path.email, { message: 'Introduce tu email' });
      email(path.email, { message: 'Introduce un email válido' });
    },
    {
      submission: {
        action: async () => {
          this.error.set(null);
          const request = { email: this.model().email.trim() };
          try {
            await firstValueFrom(this.authService.forgotPassword(request));
            this.sentTo.set(request.email);
          } catch (error) {
            this.error.set(toAuthError(error, 'forgotPassword').message);
          }
          return undefined;
        },
        onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
      },
    },
  );

  protected readonly submitting = computed(() => this.forgotForm().submitting());

  /** Vuelve al formulario (p. ej. para corregir el email). */
  protected tryAgain(): void {
    this.sentTo.set(null);
  }
}
