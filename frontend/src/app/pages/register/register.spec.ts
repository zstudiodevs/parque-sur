import { BreakpointObserver, BreakpointState } from '@angular/cdk/layout';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { Register } from './register';

describe('Register', () => {
  let fixture: ComponentFixture<Register>;
  let el: HTMLElement;
  let authService: { register: ReturnType<typeof vi.fn>; login: ReturnType<typeof vi.fn> };
  let router: Router;
  let handset: BehaviorSubject<BreakpointState>;

  const setInput = (selector: string, value: string, index = 0) => {
    const input = el.querySelectorAll<HTMLInputElement>(selector)[index];
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    fixture.detectChanges();
  };
  const stepLabel = () => el.querySelector('.progress-label')?.textContent?.trim();

  const fillStep1 = (email = 'lucia@example.com') => {
    setInput('input[type=email]', email);
    setInput('input[autocomplete=new-password]', 'Password123!', 0);
    setInput('input[autocomplete=new-password]', 'Password123!', 1);
  };
  const selectGender = (label: string) => {
    el.querySelector<HTMLElement>(
      'mat-select[aria-label="Género"] .mat-mdc-select-trigger',
    )!.click();
    fixture.detectChanges();
    const option = [...document.querySelectorAll<HTMLElement>('mat-option')].find(
      (o) => o.textContent?.trim() === label,
    );
    option!.click();
    fixture.detectChanges();
  };
  const fillStep2 = (acceptPrivacy = true) => {
    selectGender('Femenino');
    setInput('input[autocomplete=given-name]', 'Lucía');
    setInput('input[autocomplete=family-name]', 'Martínez');
    setInput('input[autocomplete=bday]', '18/04/1992');
    setInput('input[autocomplete=tel-area-code]', '11');
    setInput('input[autocomplete=tel-local]', '23456789');
    setInput('input[autocomplete=address-level2]', 'Pamplona');
    setInput('input[autocomplete=address-line1]', 'Calle Mayor');
    setInput('.address-number input', '12');
    if (acceptPrivacy) el.querySelector<HTMLInputElement>('input[type=checkbox]')!.click();
  };
  const errorTexts = () => [...el.querySelectorAll('mat-error')].map((e) => e.textContent?.trim());

  beforeEach(async () => {
    authService = { register: vi.fn(), login: vi.fn() };
    handset = new BehaviorSubject<BreakpointState>({ matches: false, breakpoints: {} });
    await TestBed.configureTestingModule({
      imports: [Register],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authService },
        { provide: BreakpointObserver, useValue: { observe: () => handset } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(Register);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  it('does not advance while step 1 is invalid', async () => {
    await submit();
    expect(stepLabel()).toBe('Paso 1 de 2');
    expect(el.textContent).toContain('Introduce tu email');
  });

  it('rejects an email without the full domain', async () => {
    fillStep1('lucia@example');
    await submit();
    expect(stepLabel()).toBe('Paso 1 de 2');
    expect(el.textContent).toContain('falta el dominio completo');

    fillStep1('lucia@example.com.ar');
    await submit();
    expect(stepLabel()).toBe('Paso 2 de 2');
  });

  it('focuses the first name when moving to step 2 on a computer', async () => {
    document.body.appendChild(el);
    fillStep1();
    await submit();
    await fixture.whenStable();

    expect(stepLabel()).toBe('Paso 2 de 2');
    expect(document.activeElement).toBe(el.querySelector('input[autocomplete=given-name]'));
    el.remove();
  });

  it('focuses step 2 itself on a phone, without opening the keyboard or marking the name', async () => {
    handset.next({ matches: true, breakpoints: {} });
    document.body.appendChild(el);
    fillStep1();
    await submit();
    await fixture.whenStable();

    expect(document.activeElement).toBe(el.querySelector('fieldset.step'));
    // Empezar por otro campo no deja "Nombre" en rojo
    el.querySelector<HTMLInputElement>('input[autocomplete=bday]')!.focus();
    fixture.detectChanges();
    expect(errorTexts()).not.toContain('Introduce tu nombre');
    el.remove();
  });

  it('requires a strong password and matching confirmation', async () => {
    setInput('input[type=email]', 'lucia@example.com');
    setInput('input[autocomplete=new-password]', 'password', 0);
    setInput('input[autocomplete=new-password]', 'otra', 1);
    await submit();

    expect(stepLabel()).toBe('Paso 1 de 2');
    expect(el.textContent).toContain('La contraseña no cumple los requisitos');
    expect(el.textContent).toContain('Las contraseñas no coinciden');
  });

  it('registers, logs in and invites to become a member', async () => {
    authService.register.mockReturnValue(of('new-id'));
    authService.login.mockReturnValue(of({}));

    fillStep1();
    await submit();
    expect(stepLabel()).toBe('Paso 2 de 2');

    fillStep2();
    await submit();

    expect(authService.register).toHaveBeenCalledWith({
      email: 'lucia@example.com',
      password: 'Password123!',
      firstName: 'Lucía',
      lastName: 'Martínez',
      phoneNumber: '+5491123456789',
      birthDate: '1992-04-18',
      gender: 'Female',
      street: 'Calle Mayor',
      streetNumber: '12',
      unit: null,
      city: 'Pamplona',
      acceptPrivacyPolicy: true,
    });
    expect(authService.login).toHaveBeenCalledWith({
      email: 'lucia@example.com',
      password: 'Password123!',
    });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/membership?bienvenida=true');
  });

  it('formats the birth date while typing and sends the floor and unit', async () => {
    authService.register.mockReturnValue(of('new-id'));
    authService.login.mockReturnValue(of({}));
    fillStep1();
    await submit();
    fillStep2();
    setInput('input[autocomplete=bday]', '12101990');
    setInput('input[autocomplete=address-line2]', ' 4B ');

    expect(el.querySelector<HTMLInputElement>('input[autocomplete=bday]')!.value).toBe(
      '12/10/1990',
    );
    await submit();

    expect(authService.register).toHaveBeenCalledWith(
      expect.objectContaining({ birthDate: '1990-10-12', unit: '4B' }),
    );
  });

  it('validates the street number and a birth date before 1900', async () => {
    fillStep1();
    await submit();
    fillStep2();
    setInput('.address-number input', '12a');
    setInput('input[autocomplete=bday]', '01011899');
    await submit();

    expect(authService.register).not.toHaveBeenCalled();
    expect(errorTexts()).toContain('Solo números, o S/N');
    expect(errorTexts()).toContain('Revisa el año');
  });

  it('accepts S/N as the street number', async () => {
    authService.register.mockReturnValue(of('new-id'));
    authService.login.mockReturnValue(of({}));
    fillStep1();
    await submit();
    fillStep2();
    setInput('.address-number input', 's/n');
    await submit();

    expect(authService.register).toHaveBeenCalledWith(
      expect.objectContaining({ streetNumber: 's/n' }),
    );
  });

  it('returns to step 1 when the email is already registered', async () => {
    authService.register.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: {
              detail: "User creation failed: Username 'lucia@example.com' is already taken.",
            },
          }),
      ),
    );

    fillStep1();
    await submit();
    fillStep2();
    await submit();

    expect(stepLabel()).toBe('Paso 1 de 2');
    expect(el.textContent).toContain('Ya existe una cuenta con este email.');
    expect(authService.login).not.toHaveBeenCalled();
  });

  it('keeps step 2 data when going back', async () => {
    fillStep1();
    await submit();
    setInput('input[autocomplete=given-name]', 'Lucía');
    el.querySelector<HTMLButtonElement>('button.back')!.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(stepLabel()).toBe('Paso 1 de 2');

    await submit();
    expect(el.querySelector<HTMLInputElement>('input[autocomplete=given-name]')!.value).toBe(
      'Lucía',
    );
  });

  it('validates the Argentine phone parts (no 0, no 15, 10 digits)', async () => {
    fillStep1();
    await submit();
    fillStep2();

    setInput('input[autocomplete=tel-area-code]', '011');
    await submit();
    expect(errorTexts()).toContain('Sin el 0');

    setInput('input[autocomplete=tel-area-code]', '11');
    setInput('input[autocomplete=tel-local]', '1523456789');
    await submit();
    expect(errorTexts()).toContain('Quita el 15');

    setInput('input[autocomplete=tel-local]', '2345678');
    await submit();
    expect(errorTexts()).toContain('Falta 1 dígito');
    expect(authService.register).not.toHaveBeenCalled();
  });

  it('rejects invalid and future birth dates', async () => {
    fillStep1();
    await submit();
    fillStep2();

    setInput('input[autocomplete=bday]', '31/02/1990');
    await submit();
    expect(errorTexts()).toContain('Fecha no válida. Usa el formato dd/mm/aaaa');

    setInput('input[autocomplete=bday]', `01/01/${new Date().getFullYear() + 1}`);
    await submit();
    expect(errorTexts().some((t) => t?.includes('no puede ser futura'))).toBe(true);
    expect(authService.register).not.toHaveBeenCalled();
  });

  it('requires accepting the privacy policy, linked from the form', async () => {
    fillStep1();
    await submit();
    fillStep2(false);
    await submit();

    expect(el.textContent).toContain('Para crear la cuenta tienes que aceptarlas');
    expect(authService.register).not.toHaveBeenCalled();
    const link = el.querySelector<HTMLAnchorElement>('.consent a')!;
    expect(link.getAttribute('href')).toBe('/privacy');
    expect(link.target).toBe('_blank');
  });
});
