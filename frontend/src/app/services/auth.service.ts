import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  catchError,
  finalize,
  map,
  Observable,
  of,
  shareReplay,
  switchMap,
  tap,
  throwError,
} from 'rxjs';
import { environment } from '../../environment/environment';
import { AuthStore } from '../stores/auth.store';
import {
  AuthTokens,
  ChangePasswordRequest,
  ForgotPasswordRequest,
  LoginRequest,
  RegisterRequest,
  ResetPasswordRequest,
} from '../types/auth.type';
import { User } from '../types/user.type';

/** Comunicación con los endpoints /api/Auth. El estado resultante se guarda en AuthStore. */
@Injectable({
  providedIn: 'root',
})
export class AuthService {
  static readonly baseUrl = `${environment.apiUrl}/auth`;

  private readonly http = inject(HttpClient);
  private readonly store = inject(AuthStore);
  private readonly baseUrl = AuthService.baseUrl;
  private refreshInFlight$: Observable<AuthTokens> | null = null;

  /** Crea la cuenta y devuelve su Id. No inicia sesión. */
  register(request: RegisterRequest): Observable<string> {
    return this.http.post<string>(`${this.baseUrl}/register`, request);
  }

  /**
   * Inicia sesión. `remember` ("Recordarme" del login) decide si la sesión sobrevive a cerrar el navegador; sin
   * indicarlo (registro, cambio de contraseña) se conserva lo elegido.
   */
  login(request: LoginRequest, remember?: boolean): Observable<User> {
    return this.http.post<AuthTokens>(`${this.baseUrl}/login`, request).pipe(
      tap((tokens) => this.store.setTokens(tokens, remember)),
      switchMap(() => this.loadCurrentUser()),
    );
  }

  loadCurrentUser(): Observable<User> {
    return this.http.get<User>(`${this.baseUrl}/me`).pipe(tap((user) => this.store.setUser(user)));
  }

  /** Renueva el par de tokens. Las llamadas concurrentes comparten la misma petición. */
  refresh(): Observable<AuthTokens> {
    this.refreshInFlight$ ??= this.http.post<AuthTokens>(`${this.baseUrl}/refresh`, null).pipe(
      tap((tokens) => this.store.setTokens(tokens)),
      finalize(() => (this.refreshInFlight$ = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.refreshInFlight$;
  }

  /** Revoca el refresh token en el backend y limpia la sesión local aunque la llamada falle. */
  logout(): Observable<void> {
    if (!this.store.isAuthenticated()) {
      this.store.clear();
      return of(undefined);
    }

    return this.http.post<void>(`${this.baseUrl}/logout`, null).pipe(
      catchError(() => of(undefined)),
      finalize(() => this.store.clear()),
      map(() => undefined),
    );
  }

  /**
   * Cambia la contraseña. El backend revoca todos los refresh tokens del usuario,
   * así que se vuelve a iniciar sesión con la contraseña nueva para obtener un par válido.
   */
  changePassword(request: ChangePasswordRequest): Observable<User> {
    const email = this.store.user()?.email;
    if (!email) return throwError(() => new Error('No authenticated user.'));

    return this.http
      .post<void>(`${this.baseUrl}/change-password`, request)
      .pipe(switchMap(() => this.login({ email, password: request.newPassword })));
  }

  /** Pide el email con el enlace para elegir una contraseña nueva (la API responde igual exista o no la cuenta). */
  forgotPassword(request: ForgotPasswordRequest): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/forgot-password`, request);
  }

  /** Elige la contraseña nueva con el token del enlace. No inicia sesión (la API cierra todas las sesiones). */
  resetPassword(request: ResetPasswordRequest): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/reset-password`, request);
  }

  /**
   * Recupera la sesión persistida al arrancar la app. Nunca falla.
   * Si el backend rechaza la sesión (4xx) se limpia; si no responde, se conservan los tokens.
   */
  restoreSession(): Observable<User | null> {
    if (!this.store.isAuthenticated()) return of(null);

    return this.loadCurrentUser().pipe(
      catchError((error: unknown) => {
        const rejected =
          error instanceof HttpErrorResponse && error.status >= 400 && error.status < 500;
        if (rejected) this.store.clear();
        return of(null);
      }),
    );
  }
}
