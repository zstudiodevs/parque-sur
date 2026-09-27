import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { AuthStore } from '../stores/auth.store';
import { authInterceptor, REFRESH_TOKEN_HEADER } from './auth.interceptor';

const api = environment.apiUrl;
const newTokens = {
  accessToken: 'new-access',
  accessTokenExpiresAt: '',
  refreshToken: 'new-refresh',
  refreshTokenExpiresAt: '',
};

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let store: AuthStore;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    store = TestBed.inject(AuthStore);
    store.setTokens({ accessToken: 'access', refreshToken: 'refresh' });
  });

  afterEach(() => httpMock.verify());

  it('adds both tokens to API requests', () => {
    http.get(`${api}/users/me`).subscribe();

    const req = httpMock.expectOne(`${api}/users/me`);
    expect(req.request.headers.get('Authorization')).toBe('Bearer access');
    expect(req.request.headers.get(REFRESH_TOKEN_HEADER)).toBe('refresh');
    req.flush({});
  });

  it('does not add tokens to requests outside the API', () => {
    http.get('https://other.example.com/data').subscribe();

    const req = httpMock.expectOne('https://other.example.com/data');
    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(req.request.headers.has(REFRESH_TOKEN_HEADER)).toBe(false);
    req.flush({});
  });

  it('refreshes once on 401 and retries the requests with the new tokens', () => {
    const results: unknown[] = [];
    http.get(`${api}/a`).subscribe((r) => results.push(r));
    http.get(`${api}/b`).subscribe((r) => results.push(r));

    httpMock.expectOne(`${api}/a`).flush(null, { status: 401, statusText: 'Unauthorized' });
    httpMock.expectOne(`${api}/b`).flush(null, { status: 401, statusText: 'Unauthorized' });

    const refresh = httpMock.expectOne(`${api}/auth/refresh`);
    expect(refresh.request.headers.get(REFRESH_TOKEN_HEADER)).toBe('refresh');
    refresh.flush(newTokens);

    const retryA = httpMock.expectOne(`${api}/a`);
    const retryB = httpMock.expectOne(`${api}/b`);
    expect(retryA.request.headers.get('Authorization')).toBe('Bearer new-access');
    expect(retryB.request.headers.get(REFRESH_TOKEN_HEADER)).toBe('new-refresh');
    retryA.flush('a');
    retryB.flush('b');

    expect(results).toEqual(['a', 'b']);
    expect(store.accessToken()).toBe('new-access');
  });

  it('clears the session when the refresh fails', () => {
    let error: unknown;
    http.get(`${api}/a`).subscribe({ error: (e) => (error = e) });

    httpMock.expectOne(`${api}/a`).flush(null, { status: 401, statusText: 'Unauthorized' });
    httpMock
      .expectOne(`${api}/auth/refresh`)
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(error).toBeTruthy();
    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('parquesur.accessToken')).toBeNull();
  });

  it('does not refresh when login fails with 401', () => {
    let error: unknown;
    http.post(`${api}/auth/login`, {}).subscribe({ error: (e) => (error = e) });

    httpMock
      .expectOne(`${api}/auth/login`)
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(error).toBeTruthy();
    httpMock.expectNone(`${api}/auth/refresh`);
  });
});
