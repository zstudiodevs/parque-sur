import { HttpErrorResponse } from '@angular/common/http';
import { toAuthError } from './auth-errors';

const httpError = (status: number, detail?: string) =>
  new HttpErrorResponse({ status, error: detail ? { detail } : null });

describe('toAuthError', () => {
  it('maps 401 on login to invalid credentials', () => {
    expect(toAuthError(httpError(401, 'Invalid email or password.'), 'login').message).toBe(
      'Email o contraseña incorrectos.',
    );
  });

  it('detects an already registered email on register', () => {
    const error = toAuthError(
      httpError(400, "User creation failed: Username 'a@b.com' is already taken."),
      'register',
    );
    expect(error.emailTaken).toBe(true);
  });

  it('maps other 400 on register to a generic validation message', () => {
    const error = toAuthError(httpError(400, 'The first name must have at least 3 characters.'), 'register');
    expect(error.emailTaken).toBeFalsy();
    expect(error.message).toContain('Revisa los datos');
  });

  it('maps network errors to an offline message', () => {
    expect(toAuthError(httpError(0), 'login').message).toContain('conectar');
  });

  it('falls back to a generic message', () => {
    expect(toAuthError(new Error('boom'), 'login').message).toContain('Algo ha fallado');
    expect(toAuthError(httpError(500), 'register').message).toContain('Algo ha fallado');
  });
});
