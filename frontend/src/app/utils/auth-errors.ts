import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { GENERIC_ERROR as GENERIC, OFFLINE_ERROR as OFFLINE } from './api-errors';

export type AuthErrorContext =
  'login' | 'register' | 'profile' | 'changePassword' | 'forgotPassword' | 'resetPassword';

export interface AuthError {
  message: string;
  /** El email ya está registrado: el formulario debe marcar el campo email. */
  emailTaken?: boolean;
  /** La contraseña actual no es correcta: el formulario debe marcar ese campo. */
  wrongPassword?: boolean;
  /** El enlace para elegir la contraseña venció o ya se usó: hay que pedir otro. */
  invalidLink?: boolean;
}

/** Código del 429 del login cuando la cuenta quedó bloqueada (el del límite por IP es `TooManyRequests`). */
const ACCOUNT_LOCKED_OUT = 'AccountLockedOut';

export const TOO_MANY_REQUESTS = 'Demasiados intentos. Espera unos minutos y vuelve a probar.';

/** Traduce los errores de la API (ProblemDetails en inglés) a mensajes para el usuario. */
export function toAuthError(error: unknown, context: AuthErrorContext): AuthError {
  if (!(error instanceof HttpErrorResponse)) return { message: GENERIC };
  if (error.status === 0) return { message: OFFLINE };

  // Límite de pedidos por IP (login, registro, recuperar la contraseña) o cuenta bloqueada por contraseñas incorrectas
  if (error.status === HttpStatusCode.TooManyRequests) {
    return error.error?.code === ACCOUNT_LOCKED_OUT
      ? {
          message:
            'Por seguridad bloqueamos el ingreso a esta cuenta durante 15 minutos. Puedes esperar o recuperar tu contraseña.',
        }
      : { message: TOO_MANY_REQUESTS };
  }

  const detail = typeof error.error?.detail === 'string' ? (error.error.detail as string) : '';

  if (context === 'login' && error.status === HttpStatusCode.Unauthorized) {
    return { message: 'Email o contraseña incorrectos.' };
  }

  if (context === 'register' && error.status === HttpStatusCode.BadRequest) {
    if (/already taken/i.test(detail)) {
      return { message: 'Ya existe una cuenta con este email.', emailTaken: true };
    }
    return { message: 'Revisa los datos: alguno no es válido.' };
  }

  if (context === 'profile' && error.status === HttpStatusCode.BadRequest) {
    return { message: 'Revisa los datos: alguno no es válido.' };
  }

  if (context === 'changePassword' && error.status === HttpStatusCode.BadRequest) {
    if (/incorrect password/i.test(detail)) {
      return { message: 'La contraseña actual no es correcta.', wrongPassword: true };
    }
    return { message: 'La contraseña nueva no cumple los requisitos.' };
  }

  if (context === 'resetPassword' && error.status === HttpStatusCode.BadRequest) {
    if (/password reset token/i.test(detail)) {
      return {
        message: 'El enlace no es válido o ya venció. Pide uno nuevo.',
        invalidLink: true,
      };
    }
    return { message: 'La contraseña nueva no cumple los requisitos.' };
  }

  return { message: GENERIC };
}
