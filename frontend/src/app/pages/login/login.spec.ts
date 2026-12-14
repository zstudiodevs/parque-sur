import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CoachesService } from '../../services/coaches.service';
import { AuthStore } from '../../stores/auth.store';
import { Login } from './login';

/** JWT sin firmar: AuthStore solo lee los claims. */
function fakeJwt(payload: Record<string, unknown>): string {
  const encode = (value: object) => btoa(JSON.stringify(value)).replace(/=+$/, '');
  return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(payload)}.signature`;
}

describe('Login', () => {
  let fixture: ComponentFixture<Login>;
  let el: HTMLElement;
  let authService: { login: ReturnType<typeof vi.fn> };
  let coachesService: { getMine: ReturnType<typeof vi.fn> };
  let router: Router;

  const setInput = (selector: string, value: string) => {
    const input = el.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  beforeEach(async () => {
    authService = { login: vi.fn() };
    coachesService = { getMine: vi.fn().mockReturnValue(of({ sports: [] })) };
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authService },
        { provide: CoachesService, useValue: coachesService },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    fixture = TestBed.createComponent(Login);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  it('does not call the API when the form is invalid', async () => {
    setInput('input[type=email]', 'no-es-un-email');
    await submit();

    expect(authService.login).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Introduce un email válido');
    expect(el.textContent).toContain('Introduce tu contraseña');
  });

  it('logs in and navigates to the return url', async () => {
    authService.login.mockReturnValue(of({}));
    fixture.componentRef.setInput('returnUrl', '/reservas');
    setInput('input[type=email]', 'test@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(authService.login).toHaveBeenCalledWith(
      { email: 'test@example.com', password: 'Password123!' },
      true,
    );
    expect(router.navigateByUrl).toHaveBeenCalledWith('/reservas');
  });

  it('logs in without remembering the session when "Recordarme" is unchecked', async () => {
    authService.login.mockReturnValue(of({}));
    const remember = el.querySelector<HTMLInputElement>('.remember input[type=checkbox]')!;
    expect(remember.checked).toBe(true);
    expect(remember.closest('label')!.textContent).toContain('Recordarme');

    remember.click();
    setInput('input[type=email]', 'test@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(authService.login).toHaveBeenCalledWith(
      { email: 'test@example.com', password: 'Password123!' },
      false,
    );
  });

  it('sends admins to the admin dashboard when there is no specific return url', async () => {
    const store = TestBed.inject(AuthStore);
    authService.login.mockImplementation(() => {
      store.setTokens({ accessToken: fakeJwt({ role: 'Admin' }), refreshToken: 'refresh' });
      return of({});
    });
    fixture.componentRef.setInput('returnUrl', '/');
    setInput('input[type=email]', 'admin@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin');
    store.clear();
  });

  it('sends the secretary to the admin dashboard too', async () => {
    const store = TestBed.inject(AuthStore);
    authService.login.mockImplementation(() => {
      store.setTokens({ accessToken: fakeJwt({ role: 'Secretary' }), refreshToken: 'refresh' });
      return of({});
    });
    setInput('input[type=email]', 'sofia@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin');
    store.clear();
  });

  it('keeps a specific return url for admins', async () => {
    const store = TestBed.inject(AuthStore);
    authService.login.mockImplementation(() => {
      store.setTokens({ accessToken: fakeJwt({ role: 'Admin' }), refreshToken: 'refresh' });
      return of({});
    });
    fixture.componentRef.setInput('returnUrl', '/membership');
    setInput('input[type=email]', 'admin@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/membership');
    store.clear();
  });

  it('ignores external return urls', async () => {
    authService.login.mockReturnValue(of({}));
    fixture.componentRef.setInput('returnUrl', '//evil.example.com');
    setInput('input[type=email]', 'test@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/');
  });

  it('shows an error message when the credentials are wrong', async () => {
    authService.login.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 401 })));
    setInput('input[type=email]', 'test@example.com');
    setInput('input[autocomplete=current-password]', 'wrong');
    await submit();
    fixture.detectChanges();

    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'Email o contraseña incorrectos.',
    );
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('shows the lockout message when the account is locked', async () => {
    authService.login.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 429,
            error: { detail: 'Too many failed login attempts.', code: 'AccountLockedOut' },
          }),
      ),
    );
    setInput('input[type=email]', 'test@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();
    fixture.detectChanges();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('bloqueamos el ingreso');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('sends coaches to their categories when there is no specific return url', async () => {
    authService.login.mockReturnValue(of({}));
    coachesService.getMine.mockReturnValue(
      of({
        sports: [
          { sportId: 's1', sportName: 'Hockey', activeCount: 3, pendingCount: 0, categories: [] },
        ],
      }),
    );
    setInput('input[type=email]', 'coach@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/coach');
  });

  it('goes home when it cannot tell whether the user coaches', async () => {
    authService.login.mockReturnValue(of({}));
    coachesService.getMine.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500 })),
    );
    setInput('input[type=email]', 'test@example.com');
    setInput('input[autocomplete=current-password]', 'Password123!');
    await submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/');
    expect(el.textContent).not.toContain('incorrectos');
  });

  it('links to password recovery carrying the email already typed', async () => {
    const link = () => el.querySelector<HTMLAnchorElement>('a.forgot')!;
    expect(link().getAttribute('href')).toBe('/forgot-password');

    setInput('input[type=email]', 'juana@parquesur.test');
    await fixture.whenStable();

    expect(link().getAttribute('href')).toBe('/forgot-password?email=juana@parquesur.test');
  });
});
