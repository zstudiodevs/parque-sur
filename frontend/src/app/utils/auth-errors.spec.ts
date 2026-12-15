import { HttpErrorResponse } from '@angular/common/http';
import { TOO_MANY_REQUESTS, toAuthError } from './auth-errors';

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
    const error = toAuthError(
      httpError(400, 'The first name must have at least 3 characters.'),
      'register',
    );
    expect(error.emailTaken).toBeFalsy();
    expect(error.message).toContain('Revisa los datos');
  });

  it('detects a wrong current password on change password', () => {
    const error = toAuthError(
      httpError(400, 'Password change failed: Incorrect password.'),
      'changePassword',
    );
    expect(error.wrongPassword).toBe(true);
    expect(error.message).toBe('La contraseña actual no es correcta.');
  });

  it('maps other 400 on change password to the password rules message', () => {
    const error = toAuthError(
      httpError(400, 'Password change failed: Passwords must have at least one digit.'),
      'changePassword',
    );
    expect(error.wrongPassword).toBeFalsy();
    expect(error.message).toContain('requisitos');
  });

  it('maps 400 on profile to a validation message', () => {
    expect(toAuthError(httpError(400, 'Invalid city.'), 'profile').message).toContain(
      'Revisa los datos',
    );
  });

  it('maps network errors to an offline message', () => {
    expect(toAuthError(httpError(0), 'login').message).toContain('conectar');
  });

  it('falls back to a generic message', () => {
    expect(toAuthError(new Error('boom'), 'login').message).toContain('Algo ha fallado');
    expect(toAuthError(httpError(500), 'register').message).toContain('Algo ha fallado');
  });

  it('detects an invalid or expired link on reset password', () => {
    const error = toAuthError(
      httpError(400, 'Invalid or expired password reset token.'),
      'resetPassword',
    );
    expect(error.invalidLink).toBe(true);
    expect(error.message).toContain('Pide uno nuevo');
  });

  it('maps other 400 on reset password to the password rules message', () => {
    const error = toAuthError(
      httpError(400, 'Password change failed: Passwords must have at least one digit.'),
      'resetPassword',
    );
    expect(error.invalidLink).toBeFalsy();
    expect(error.message).toContain('requisitos');
  });

  it.each(['login', 'register', 'forgotPassword'] as const)(
    'maps the rate limit (429) on %s to a wait message',
    (context) => {
      const error = new HttpErrorResponse({
        status: 429,
        error: { detail: 'Too many requests. Try again later.', code: 'TooManyRequests' },
      });
      expect(toAuthError(error, context).message).toBe(TOO_MANY_REQUESTS);
    },
  );

  it('maps a locked account on login to the lockout message', () => {
    const error = new HttpErrorResponse({
      status: 429,
      error: { detail: 'Too many failed login attempts.', code: 'AccountLockedOut' },
    });
    const message = toAuthError(error, 'login').message;
    expect(message).toContain('bloqueamos el ingreso');
    expect(message).toContain('recuperar tu contraseña');
  });
});
