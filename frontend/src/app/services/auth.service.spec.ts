import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { authInterceptor } from '../interceptors/auth.interceptor';
import { AuthStore } from '../stores/auth.store';
import { User } from '../types/user.type';
import { AuthService } from './auth.service';

const api = `${environment.apiUrl}/auth`;
const tokens = {
  accessToken: 'access',
  accessTokenExpiresAt: '',
  refreshToken: 'refresh',
  refreshTokenExpiresAt: '',
};
const user: User = {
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
};

describe('AuthService', () => {
  let service: AuthService;
  let store: AuthStore;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(AuthService);
    store = TestBed.inject(AuthStore);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('login stores the tokens and loads the current user', () => {
    let result: User | undefined;
    service.login({ email: user.email, password: 'Password123!' }).subscribe((u) => (result = u));

    httpMock.expectOne(`${api}/login`).flush(tokens);
    const me = httpMock.expectOne(`${api}/me`);
    expect(me.request.headers.get('Authorization')).toBe('Bearer access');
    me.flush(user);

    expect(result).toEqual(user);
    expect(store.user()).toEqual(user);
    expect(store.isAuthenticated()).toBe(true);
    expect(localStorage.getItem('parquesur.refreshToken')).toBe('refresh');
  });

  it('login without "remember me" keeps the session only for the browser session', () => {
    service.login({ email: user.email, password: 'Password123!' }, false).subscribe();

    httpMock.expectOne(`${api}/login`).flush(tokens);
    httpMock.expectOne(`${api}/me`).flush(user);

    expect(store.isAuthenticated()).toBe(true);
    expect(localStorage.getItem('parquesur.refreshToken')).toBeNull();
    expect(sessionStorage.getItem('parquesur.refreshToken')).toBe('refresh');
  });

  it('logout clears the session even if the API call fails', () => {
    store.setTokens(tokens);
    service.logout().subscribe();

    httpMock.expectOne(`${api}/logout`).flush(null, { status: 500, statusText: 'Server Error' });

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('parquesur.accessToken')).toBeNull();
  });

  it('changePassword logs in again with the new password', () => {
    store.setTokens(tokens);
    store.setUser(user);
    service.changePassword({ currentPassword: 'old', newPassword: 'NewPassword123!' }).subscribe();

    httpMock
      .expectOne(`${api}/change-password`)
      .flush(null, { status: 204, statusText: 'No Content' });
    const login = httpMock.expectOne(`${api}/login`);
    expect(login.request.body).toEqual({ email: user.email, password: 'NewPassword123!' });
    login.flush({ ...tokens, accessToken: 'new-access' });
    httpMock.expectOne(`${api}/me`).flush(user);

    expect(store.accessToken()).toBe('new-access');
  });

  it('restoreSession does nothing without stored tokens', () => {
    let result: User | null | undefined;
    service.restoreSession().subscribe((u) => (result = u));
    expect(result).toBeNull();
  });

  it('restoreSession loads the user when tokens are stored', () => {
    store.setTokens(tokens);
    service.restoreSession().subscribe();

    httpMock.expectOne(`${api}/me`).flush(user);
    expect(store.user()).toEqual(user);
  });

  it('restoreSession clears the session when the backend rejects it', () => {
    store.setTokens(tokens);
    service.restoreSession().subscribe();

    httpMock.expectOne(`${api}/me`).flush(null, { status: 401, statusText: 'Unauthorized' });
    httpMock.expectOne(`${api}/refresh`).flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(store.isAuthenticated()).toBe(false);
  });

  it('restoreSession keeps the tokens when the API is unreachable', () => {
    store.setTokens(tokens);
    service.restoreSession().subscribe();

    httpMock.expectOne(`${api}/me`).error(new ProgressEvent('error'), { status: 0 });
    expect(store.isAuthenticated()).toBe(true);
  });

  it('forgotPassword posts the email without touching the session', () => {
    let completed = false;
    service.forgotPassword({ email: 'test@example.com' }).subscribe(() => (completed = true));

    const req = httpMock.expectOne(`${api}/forgot-password`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ email: 'test@example.com' });
    req.flush(null, { status: 204, statusText: 'No Content' });
    expect(completed).toBe(true);
    expect(store.isAuthenticated()).toBe(false);
  });

  it('resetPassword posts the token and the new password without logging in', () => {
    service.resetPassword({ token: 'abc', newPassword: 'Nueva456?' }).subscribe();

    const req = httpMock.expectOne(`${api}/reset-password`);
    expect(req.request.body).toEqual({ token: 'abc', newPassword: 'Nueva456?' });
    req.flush(null, { status: 204, statusText: 'No Content' });
    expect(store.isAuthenticated()).toBe(false);
  });
});
