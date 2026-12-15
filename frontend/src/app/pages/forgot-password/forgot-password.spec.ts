import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { ForgotPassword } from './forgot-password';

describe('ForgotPassword', () => {
  let fixture: ComponentFixture<ForgotPassword>;
  let el: HTMLElement;
  let authService: { forgotPassword: ReturnType<typeof vi.fn> };

  const input = () => el.querySelector<HTMLInputElement>('input[type=email]')!;
  const setEmail = (value: string) => {
    input().value = value;
    input().dispatchEvent(new Event('input'));
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  beforeEach(async () => {
    authService = { forgotPassword: vi.fn().mockReturnValue(of(undefined)) };
    await TestBed.configureTestingModule({
      imports: [ForgotPassword],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    }).compileComponents();

    fixture = TestBed.createComponent(ForgotPassword);
    el = fixture.nativeElement;
  });

  it('does not call the API with an invalid email', async () => {
    await fixture.whenStable();
    setEmail('no-es-un-email');
    await submit();

    expect(authService.forgotPassword).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Introduce un email válido');
  });

  it('sends the trimmed email and shows the confirmation without saying if the account exists', async () => {
    await fixture.whenStable();
    setEmail(' juana@parquesur.test ');
    await submit();

    expect(authService.forgotPassword).toHaveBeenCalledWith({ email: 'juana@parquesur.test' });
    expect(el.querySelector('h1')!.textContent).toContain('Revisa tu email');
    expect(el.textContent).toContain('Si hay una cuenta con juana@parquesur.test');
  });

  it('goes back to the form to use another email', async () => {
    await fixture.whenStable();
    setEmail('juana@parquesur.test');
    await submit();

    [...el.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Usar otro email'))!
      .click();
    await fixture.whenStable();

    expect(input().value).toBe('juana@parquesur.test');
  });

  it('prefills the email from the query param', async () => {
    fixture.componentRef.setInput('email', 'pedro@parquesur.test');
    await fixture.whenStable();

    expect(input().value).toBe('pedro@parquesur.test');
  });

  it('shows the offline message when the API does not answer', async () => {
    authService.forgotPassword.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 0 })),
    );
    await fixture.whenStable();
    setEmail('juana@parquesur.test');
    await submit();

    expect(el.querySelector('[role=alert]')!.textContent).toContain('conectar');
    expect(el.querySelector('h1')!.textContent).toContain('¿Olvidaste tu contraseña?');
  });

  it('asks to wait when the API rate limits the request', async () => {
    authService.forgotPassword.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 429, error: { code: 'TooManyRequests' } })),
    );
    await fixture.whenStable();
    setEmail('juana@parquesur.test');
    await submit();

    expect(el.querySelector('[role=alert]')!.textContent).toContain('Demasiados intentos');
    expect(el.querySelector('h1')!.textContent).toContain('¿Olvidaste tu contraseña?');
  });
});
