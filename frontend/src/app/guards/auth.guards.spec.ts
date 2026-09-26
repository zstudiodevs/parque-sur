import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { AuthStore } from '../stores/auth.store';
import { authGuard, guestGuard } from './auth.guards';

describe('auth guards', () => {
  let store: AuthStore;
  let router: Router;
  const route = {} as ActivatedRouteSnapshot;
  const state = (url: string) => ({ url }) as RouterStateSnapshot;

  beforeEach(() => {
    localStorage.clear();
    store = TestBed.inject(AuthStore);
    router = TestBed.inject(Router);
  });

  const run = (guard: typeof authGuard, url = '/') =>
    TestBed.runInInjectionContext(() => guard(route, state(url)));

  it('authGuard allows authenticated users', () => {
    store.setTokens({ accessToken: 'a', refreshToken: 'r' });
    expect(run(authGuard)).toBe(true);
  });

  it('authGuard redirects guests to /login keeping the requested url', () => {
    const result = run(authGuard, '/reservas?dia=1') as UrlTree;
    expect(router.serializeUrl(result)).toBe('/login?returnUrl=%2Freservas%3Fdia%3D1');
  });

  it('guestGuard allows guests', () => {
    expect(run(guestGuard)).toBe(true);
  });

  it('guestGuard redirects authenticated users home', () => {
    store.setTokens({ accessToken: 'a', refreshToken: 'r' });
    expect(router.serializeUrl(run(guestGuard) as UrlTree)).toBe('/');
  });
});
