import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { ResetPassword } from './reset-password';

describe('ResetPassword', () => {
  let fixture: ComponentFixture<ResetPassword>;
  let el: HTMLElement;
  let authService: { resetPassword: ReturnType<typeof vi.fn> };

  const setPasswords = (password: string, confirm = password) => {
    const [first, second] = el.querySelectorAll<HTMLInputElement>('input');
    first.value = password;
    first.dispatchEvent(new Event('input'));
    second.value = confirm;
    second.dispatchEvent(new Event('input'));
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  const heading = () => el.querySelector('h1')!.textContent;

  beforeEach(async () => {
    authService = { resetPassword: vi.fn().mockReturnValue(of(undefined)) };
    await TestBed.configureTestingModule({
      imports: [ResetPassword],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    }).compileComponents();

    fixture = TestBed.createComponent(ResetPassword);
    el = fixture.nativeElement;
  });

  const withToken = async (token = 'abc') => {
    fixture.componentRef.setInput('token', token);
    await fixture.whenStable();
  };

  it('without a token, asks for another link', async () => {
    await fixture.whenStable();

    expect(heading()).toContain('El enlace no sirve');
    expect(el.querySelector('a[href="/forgot-password"]')).not.toBeNull();
    expect(el.querySelector('form')).toBeNull();
  });

  it('checks the password rules and the confirmation before calling the API', async () => {
    await withToken();
    setPasswords('corta', 'otra');
    await submit();

    expect(authService.resetPassword).not.toHaveBeenCalled();
    expect(el.textContent).toContain('La contraseña no cumple los requisitos');
    expect(el.textContent).toContain('Las contraseñas no coinciden');
  });

  it('marks each rule as it is met', async () => {
    await withToken();
    setPasswords('abcdefgh');
    await fixture.whenStable();

    const ok = [...el.querySelectorAll('.rules li.ok')].map((li) => li.textContent?.trim());
    expect(ok).toEqual(['check_circle 8+ caracteres', 'check_circle Una minúscula']);
  });

  it('sends the token with the new password and then offers to log in', async () => {
    await withToken('abc');
    setPasswords('Nueva456?');
    await submit();

    expect(authService.resetPassword).toHaveBeenCalledWith({
      token: 'abc',
      newPassword: 'Nueva456?',
    });
    expect(heading()).toContain('Contraseña cambiada');
    expect(el.querySelector('a[href="/login"]')).not.toBeNull();
  });

  it('an expired or used link asks for another one', async () => {
    authService.resetPassword.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { detail: 'Invalid or expired password reset token.' },
          }),
      ),
    );
    await withToken();
    setPasswords('Nueva456?');
    await submit();

    expect(heading()).toContain('El enlace no sirve');
  });

  it('a password the API rejects keeps the form with the message', async () => {
    authService.resetPassword.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { detail: 'Password change failed: Passwords must be at least 8 characters.' },
          }),
      ),
    );
    await withToken();
    setPasswords('Nueva456?');
    await submit();

    expect(heading()).toContain('Elige una contraseña nueva');
    expect(el.querySelector('[role=alert]')!.textContent).toContain('no cumple los requisitos');
  });
});
