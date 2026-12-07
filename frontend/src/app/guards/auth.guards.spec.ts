import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { AuthStore } from '../stores/auth.store';
import { adminGuard, authGuard, guestGuard, staffGuard } from './auth.guards';

const fakeJwt = (payload: object) => `h.${btoa(JSON.stringify(payload)).replace(/=+$/, '')}.s`;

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

  it('adminGuard allows users with the Admin role', () => {
    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Admin' }), refreshToken: 'r' });
    expect(run(adminGuard)).toBe(true);
  });

  it('adminGuard redirects other users home', () => {
    store.setTokens({ accessToken: fakeJwt({ sub: '1' }), refreshToken: 'r' });
    expect(router.serializeUrl(run(adminGuard) as UrlTree)).toBe('/');
  });

  it('adminGuard redirects the secretary home', () => {
    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Secretary' }), refreshToken: 'r' });
    expect(router.serializeUrl(run(adminGuard) as UrlTree)).toBe('/');
  });

  it('staffGuard allows the Admin and the Secretary', () => {
    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Secretary' }), refreshToken: 'r' });
    expect(run(staffGuard)).toBe(true);
    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Admin' }), refreshToken: 'r' });
    expect(run(staffGuard)).toBe(true);
  });

  it('staffGuard redirects other users home', () => {
    store.setTokens({ accessToken: fakeJwt({ sub: '1' }), refreshToken: 'r' });
    expect(router.serializeUrl(run(staffGuard) as UrlTree)).toBe('/');
  });
});
