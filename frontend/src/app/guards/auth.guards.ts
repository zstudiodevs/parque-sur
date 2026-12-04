import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from '../stores/auth.store';

/** Solo usuarios con sesión. Si no hay sesión, redirige a /login conservando la URL pedida. */
export const authGuard: CanActivateFn = (_route, state) => {
  if (inject(AuthStore).isAuthenticated()) return true;
  return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

/** Personal de administración: Admin o Secretaría (usar debajo de authGuard). El resto vuelve al inicio. */
export const staffGuard: CanActivateFn = () => {
  if (inject(AuthStore).isStaff()) return true;
  return inject(Router).createUrlTree(['/']);
};

/** Solo administradores (usar debajo de authGuard). El resto vuelve al inicio. */
export const adminGuard: CanActivateFn = () => {
  if (inject(AuthStore).isAdmin()) return true;
  return inject(Router).createUrlTree(['/']);
};

/** Solo usuarios sin sesión (login, registro). Si ya hay sesión, redirige al inicio. */
export const guestGuard: CanActivateFn = () => {
  if (!inject(AuthStore).isAuthenticated()) return true;
  return inject(Router).createUrlTree(['/']);
};
