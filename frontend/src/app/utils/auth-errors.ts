import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';

export type AuthErrorContext = 'login' | 'register';

export interface AuthError {
  message: string;
  /** El email ya está registrado: el formulario debe marcar el campo email. */
  emailTaken?: boolean;
}

const GENERIC = 'Algo ha fallado. Inténtalo de nuevo en unos segundos.';
const OFFLINE = 'No se puede conectar con el servidor. Revisa tu conexión.';

/** Traduce los errores de la API (ProblemDetails en inglés) a mensajes para el usuario. */
export function toAuthError(error: unknown, context: AuthErrorContext): AuthError {
  if (!(error instanceof HttpErrorResponse)) return { message: GENERIC };
  if (error.status === 0) return { message: OFFLINE };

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

  return { message: GENERIC };
}
