import { TestBed } from '@angular/core/testing';
import { AuthStore } from './auth.store';

function fakeJwt(payload: Record<string, unknown>): string {
  const encode = (value: object) =>
    btoa(JSON.stringify(value)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
  return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(payload)}.signature`;
}

describe('AuthStore', () => {
  beforeEach(() => localStorage.clear());

  const createStore = () => {
    TestBed.resetTestingModule();
    return TestBed.inject(AuthStore);
  };

  it('starts unauthenticated when localStorage is empty', () => {
    const store = createStore();
    expect(store.isAuthenticated()).toBe(false);
    expect(store.accessToken()).toBeNull();
    expect(store.roles()).toEqual([]);
  });

  it('persists tokens and restores them in a new instance', () => {
    createStore().setTokens({ accessToken: 'access', refreshToken: 'refresh' });
    expect(localStorage.getItem('parquesur.accessToken')).toBe('access');
    expect(localStorage.getItem('parquesur.refreshToken')).toBe('refresh');

    const restored = createStore();
    expect(restored.isAuthenticated()).toBe(true);
    expect(restored.accessToken()).toBe('access');
    expect(restored.refreshToken()).toBe('refresh');
  });

  it('without "remember me", keeps the session in sessionStorage, also after a refresh', () => {
    const store = createStore();
    store.setTokens({ accessToken: 'access', refreshToken: 'refresh' }, false);
    expect(localStorage.getItem('parquesur.accessToken')).toBeNull();
    expect(sessionStorage.getItem('parquesur.accessToken')).toBe('access');

    // Un refresh no dice nada: los tokens nuevos quedan donde estaban
    store.setTokens({ accessToken: 'access2', refreshToken: 'refresh2' });
    expect(localStorage.getItem('parquesur.accessToken')).toBeNull();
    expect(sessionStorage.getItem('parquesur.refreshToken')).toBe('refresh2');

    // Al recargar la página la sesión sigue (misma pestaña) y sigue sin recordarse
    const restored = createStore();
    expect(restored.accessToken()).toBe('access2');
    restored.setTokens({ accessToken: 'access3', refreshToken: 'refresh3' });
    expect(localStorage.getItem('parquesur.accessToken')).toBeNull();
    expect(sessionStorage.getItem('parquesur.accessToken')).toBe('access3');
  });

  it('moves the session when logging in again with the other choice', () => {
    const store = createStore();
    store.setTokens({ accessToken: 'a', refreshToken: 'r' }, false);
    store.setTokens({ accessToken: 'b', refreshToken: 's' }, true);
    expect(sessionStorage.getItem('parquesur.accessToken')).toBeNull();
    expect(localStorage.getItem('parquesur.accessToken')).toBe('b');

    store.setTokens({ accessToken: 'c', refreshToken: 't' }, false);
    expect(localStorage.getItem('parquesur.accessToken')).toBeNull();
    expect(sessionStorage.getItem('parquesur.accessToken')).toBe('c');
  });

  it('clearing a session without "remember me" empties sessionStorage and remembers the next one', () => {
    const store = createStore();
    store.setTokens({ accessToken: 'a', refreshToken: 'r' }, false);
    store.clear();
    expect(sessionStorage.getItem('parquesur.accessToken')).toBeNull();

    store.setTokens({ accessToken: 'b', refreshToken: 's' });
    expect(localStorage.getItem('parquesur.accessToken')).toBe('b');
  });

  it('clears state and localStorage', () => {
    const store = createStore();
    store.setTokens({ accessToken: 'access', refreshToken: 'refresh' });
    store.setUser({
      id: '1',
      firstName: 'Test',
      lastName: 'User',
      email: 'test@example.com',
      address: 'Rosario - Calle 1',
      street: 'Calle',
      streetNumber: '1',
      unit: null,
      city: 'Pamplona',
      birthDate: '1990-01-01',
      gender: 'Female',
      phoneNumber: '+34600000000',
      whatsAppConsentAt: null,
    });

    store.clear();

    expect(store.isAuthenticated()).toBe(false);
    expect(store.user()).toBeNull();
    expect(localStorage.getItem('parquesur.accessToken')).toBeNull();
    expect(localStorage.getItem('parquesur.refreshToken')).toBeNull();
  });

  it('reads roles from the access token', () => {
    const store = createStore();
    store.setTokens({
      accessToken: fakeJwt({ sub: '1', role: ['Admin', 'Staff'] }),
      refreshToken: 'r',
    });
    expect(store.roles()).toEqual(['Admin', 'Staff']);

    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Admin' }), refreshToken: 'r' });
    expect(store.roles()).toEqual(['Admin']);

    store.setTokens({ accessToken: 'not-a-jwt', refreshToken: 'r' });
    expect(store.roles()).toEqual([]);
  });

  it('exposes isAdmin from the Admin role', () => {
    const store = createStore();
    expect(store.isAdmin()).toBe(false);

    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Admin' }), refreshToken: 'r' });
    expect(store.isAdmin()).toBe(true);

    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: ['Staff'] }), refreshToken: 'r' });
    expect(store.isAdmin()).toBe(false);
  });

  it('exposes isStaff for the Admin and the Secretary roles', () => {
    const store = createStore();
    expect(store.isStaff()).toBe(false);

    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Secretary' }), refreshToken: 'r' });
    expect([store.isStaff(), store.isAdmin()]).toEqual([true, false]);

    store.setTokens({ accessToken: fakeJwt({ sub: '1', role: 'Admin' }), refreshToken: 'r' });
    expect([store.isStaff(), store.isAdmin()]).toEqual([true, true]);
  });
});
