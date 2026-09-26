import { HttpErrorResponse } from '@angular/common/http';
import { toApiErrorMessage } from './api-errors';

const httpError = (status: number, code?: string) =>
  new HttpErrorResponse({ status, error: code ? { detail: 'English detail', code } : null });

describe('toApiErrorMessage', () => {
  it('translates known error codes', () => {
    expect(toApiErrorMessage(httpError(409, 'SportNameAlreadyExists'))).toBe(
      'Ya existe un deporte con ese nombre.',
    );
    expect(toApiErrorMessage(httpError(400, 'MixedCategoryMaxAge'))).toContain('mixtas');
  });

  it('falls back to a message per status for unknown codes', () => {
    expect(toApiErrorMessage(httpError(400, 'SomethingNew'))).toContain('Revisa los datos');
    expect(toApiErrorMessage(httpError(403))).toContain('permisos');
    expect(toApiErrorMessage(httpError(404))).toContain('No se encontró');
    expect(toApiErrorMessage(httpError(500))).toContain('Algo ha fallado');
  });

  it('maps network errors to an offline message', () => {
    expect(toApiErrorMessage(httpError(0))).toContain('conectar');
  });

  it('unwraps errors wrapped by resources', () => {
    const wrapped = new Error('wrapped', { cause: httpError(409, 'SportNameAlreadyExists') });
    expect(toApiErrorMessage(wrapped)).toBe('Ya existe un deporte con ese nombre.');
  });

  it('returns a generic message for non HTTP errors', () => {
    expect(toApiErrorMessage(new Error('boom'))).toContain('Algo ha fallado');
  });
});
