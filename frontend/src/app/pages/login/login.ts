import { Component, computed, inject, input, signal } from '@angular/core';
import { email, form, FormField, FormRoot, required } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { catchError, firstValueFrom, map, of } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CoachesService } from '../../services/coaches.service';
import { AuthStore } from '../../stores/auth.store';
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
  private readonly store = inject(AuthStore);
  private readonly coachesService = inject(CoachesService);

  /** Query param `returnUrl` (lo añade el authGuard). */
  readonly returnUrl = input<string>();

  protected readonly model = signal<LoginRequest & { remember: boolean }>({
    email: '',
    password: '',
    remember: true,
  });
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
            const { email, password, remember } = this.model();
            await firstValueFrom(this.authService.login({ email, password }, remember));
          } catch (error) {
            this.error.set(toAuthError(error, 'login').message);
            return undefined;
          }
          await this.router.navigateByUrl(await this.landingUrl());
          return undefined;
        },
        onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
      },
    },
  );

  protected readonly submitting = computed(() => this.loginForm().submitting());

  /**
   * Adónde ir tras iniciar sesión: la `returnUrl` si es una ruta interna concreta (solo internas, para evitar
   * redirecciones abiertas); si no hay (o es el inicio), los Admin van al panel de administración y quien entrena
   * alguna categoría, a "Mis categorías". Si no se puede saber si entrena, va al inicio.
   */
  private async landingUrl(): Promise<string> {
    const url = this.returnUrl();
    const safe = url?.startsWith('/') && !url.startsWith('//') ? url : null;
    if (safe && safe !== '/') return safe;
    if (this.store.isStaff()) return '/admin';

    const isCoach = await firstValueFrom(
      this.coachesService.getMine().pipe(
        map((dashboard) => dashboard.sports.length > 0),
        catchError(() => of(false)),
      ),
    );
    return isCoach ? '/coach' : '/';
  }
}
