import {
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpRequest,
  HttpStatusCode,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../environment/environment';
import { AuthService } from '../services/auth.service';
import { AuthStore } from '../stores/auth.store';

export const REFRESH_TOKEN_HEADER = 'X-Refresh-Token';

/** Endpoints en los que un 401 no debe disparar un refresh. */
const NO_REFRESH_PATHS = ['/login', '/register', '/refresh'].map(
  (path) => `${AuthService.baseUrl}${path}`,
);

/**
 * Añade el access token (Authorization) y el refresh token (X-Refresh-Token) a las peticiones a la API.
 * Ante un 401 renueva los tokens una vez y reintenta la petición.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(environment.apiUrl)) return next(request);

  const store = inject(AuthStore);
  const authService = inject(AuthService);

  const withTokens = (req: HttpRequest<unknown>) => {
    const headers: Record<string, string> = {};
    const accessToken = store.accessToken();
    const refreshToken = store.refreshToken();
    if (accessToken) headers['Authorization'] = `Bearer ${accessToken}`;
    if (refreshToken) headers[REFRESH_TOKEN_HEADER] = refreshToken;
    return req.clone({ setHeaders: headers });
  };

  return next(withTokens(request)).pipe(
    catchError((error: unknown) => {
      const canRefresh =
        error instanceof HttpErrorResponse &&
        error.status === HttpStatusCode.Unauthorized &&
        !!store.refreshToken() &&
        !NO_REFRESH_PATHS.some((path) => request.url.startsWith(path));
      if (!canRefresh) return throwError(() => error);

      return authService.refresh().pipe(
        catchError((refreshError: unknown) => {
          store.clear();
          return throwError(() => refreshError);
        }),
        switchMap(() => next(withTokens(request))),
      );
    }),
  );
};
