import { provideRouter } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of, Subject, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { UsersService } from '../../services/users.service';
import { AuthStore } from '../../stores/auth.store';
import { User } from '../../types/user.type';
import { Profile } from './profile';

const user = (overrides: Partial<User> = {}): User => ({
  id: 'u1',
  firstName: 'Ana',
  lastName: 'Pérez',
  email: 'ana@example.com',
  address: 'Rosario - Calle 1',
  street: 'Calle',
  streetNumber: '1',
  unit: null,
  city: 'Rosario',
  birthDate: '1990-05-01',
  gender: 'Female',
  phoneNumber: '+5493411234567',
  whatsAppConsentAt: null,
  ...overrides,
});

describe('Profile', () => {
  let fixture: ComponentFixture<Profile>;
  let el: HTMLElement;
  let store: AuthStore;
  let users: {
    updateProfile: ReturnType<typeof vi.fn>;
    setWhatsAppConsent: ReturnType<typeof vi.fn>;
  };
  let auth: { changePassword: ReturnType<typeof vi.fn>; loadCurrentUser: ReturnType<typeof vi.fn> };
  let snackBar: { open: ReturnType<typeof vi.fn> };

  const input = (autocomplete: string, index = 0) =>
    el.querySelectorAll<HTMLInputElement>(`input[autocomplete=${autocomplete}]`)[index];
  const type = async (field: HTMLInputElement, value: string) => {
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const forms = () => el.querySelectorAll('form');
  const submit = async (form: HTMLFormElement) => {
    form.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  const saveButton = () => forms()[0].querySelector<HTMLButtonElement>('button[type=submit]')!;
  const toggle = () => el.querySelector<HTMLButtonElement>('mat-slide-toggle button[role=switch]')!;

  async function render(current: User | null = user()) {
    users = {
      // Como el real, vuelca el usuario guardado en el store
      updateProfile: vi.fn((request) => {
        const saved = { ...store.user()!, ...request };
        store.setUser(saved);
        return of(saved);
      }),
      setWhatsAppConsent: vi.fn((consent: boolean) => {
        const saved = {
          ...store.user()!,
          whatsAppConsentAt: consent ? '2026-10-30T15:00:00Z' : null,
        };
        store.setUser(saved);
        return of(saved);
      }),
    };
    auth = { changePassword: vi.fn(() => of(undefined)), loadCurrentUser: vi.fn() };
    snackBar = { open: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [Profile],
      providers: [
        provideRouter([]),
        { provide: UsersService, useValue: users },
        { provide: AuthService, useValue: auth },
        { provide: MatSnackBar, useValue: snackBar },
      ],
    }).compileComponents();
    store = TestBed.inject(AuthStore);
    store.setUser(current);
    fixture = TestBed.createComponent(Profile);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  afterEach(() => localStorage.clear());

  describe('personal data', () => {
    it('shows the user data and the email, which cannot be changed', async () => {
      await render();

      expect(el.querySelector('.account')?.textContent).toContain('ana@example.com');
      expect(input('given-name').value).toBe('Ana');
      expect(input('family-name').value).toBe('Pérez');
      expect(input('bday').value).toBe('01/05/1990');
      expect(input('tel-area-code').value + input('tel-local').value).toBe('3411234567');
      expect(input('address-level2').value).toBe('Rosario');
      expect(input('address-line1').value).toBe('Calle');
      expect(el.querySelector<HTMLInputElement>('.address-number input')!.value).toBe('1');
      expect(el.querySelector('.address-notice')).toBeNull();
    });

    it('asks an account from before the split address to complete the number', async () => {
      await render(user({ street: 'Calle 1 piso 3', streetNumber: null, unit: null }));

      expect(el.querySelector('.address-notice')?.textContent).toContain('va por partes');
      expect(input('address-line1').value).toBe('Calle 1 piso 3');
      expect(el.querySelector<HTMLInputElement>('.address-number input')!.value).toBe('');

      await submit(forms()[0]);

      expect(users.updateProfile).not.toHaveBeenCalled();
      expect(el.textContent).toContain('Introduce el número');
    });

    it('only lets save when something changed', async () => {
      await render();
      expect(saveButton().disabled).toBe(true);

      await type(input('given-name'), 'Anabela');

      expect(saveButton().disabled).toBe(false);
      expect(el.textContent).toContain('Descartar');
    });

    it('saves the changes with the phone recomposed and resets the form', async () => {
      await render();
      await type(input('given-name'), ' Anabela ');
      await type(input('address-level2'), 'Funes');

      await submit(forms()[0]);

      expect(users.updateProfile).toHaveBeenCalledWith({
        firstName: ' Anabela ',
        lastName: 'Pérez',
        street: 'Calle',
        streetNumber: '1',
        unit: null,
        city: 'Funes',
        birthDate: '1990-05-01',
        gender: 'Female',
        phoneNumber: '+5493411234567',
      });
      expect(snackBar.open).toHaveBeenCalledWith('Datos guardados', undefined, { duration: 3000 });
      expect(saveButton().disabled).toBe(true);
    });

    it('validates before saving', async () => {
      await render();
      await type(input('given-name'), '');
      await type(input('tel-local'), '12');

      await submit(forms()[0]);

      expect(users.updateProfile).not.toHaveBeenCalled();
      expect(el.textContent).toContain('Introduce tu nombre');
    });

    it('discards the changes', async () => {
      await render();
      await type(input('given-name'), 'Otra');

      [...el.querySelectorAll<HTMLButtonElement>('button')]
        .find((b) => b.textContent?.trim() === 'Descartar')!
        .click();
      await fixture.whenStable();

      expect(input('given-name').value).toBe('Ana');
      expect(saveButton().disabled).toBe(true);
    });

    it('shows the API error', async () => {
      await render();
      users.updateProfile.mockReturnValue(
        throwError(() => new HttpErrorResponse({ status: 400, error: { detail: 'Invalid' } })),
      );
      await type(input('given-name'), 'Anabela');

      await submit(forms()[0]);

      expect(el.querySelector('[role=alert]')?.textContent).toContain('Revisa los datos');
    });
  });

  describe('WhatsApp notices', () => {
    it('is off without consent and shows the phone it will write to', async () => {
      await render();

      expect(toggle().getAttribute('aria-checked')).toBe('false');
      expect(el.textContent).toContain('+54 9 341 123-4567');
      expect(el.textContent).not.toContain('Aceptado el');
    });

    it('saves the consent when turned on and shows when it was accepted', async () => {
      await render();

      toggle().click();
      await fixture.whenStable();

      expect(users.setWhatsAppConsent).toHaveBeenCalledWith(true);
      expect(toggle().getAttribute('aria-checked')).toBe('true');
      expect(el.textContent).toContain('Aceptado el 30/10/2026');
      expect(snackBar.open).toHaveBeenCalledWith(
        'Vas a recibir los avisos por WhatsApp',
        'Cerrar',
        expect.anything(),
      );
    });

    it('withdraws the consent', async () => {
      await render(user({ whatsAppConsentAt: '2026-10-30T15:00:00Z' }));
      expect(toggle().getAttribute('aria-checked')).toBe('true');

      toggle().click();
      await fixture.whenStable();

      expect(users.setWhatsAppConsent).toHaveBeenCalledWith(false);
      expect(el.textContent).not.toContain('Aceptado el');
      expect(snackBar.open).toHaveBeenCalledWith(
        'Ya no vas a recibir avisos por WhatsApp',
        'Cerrar',
        expect.anything(),
      );
    });

    it('goes back if saving fails', async () => {
      await render();
      // Falla después, como una petición real
      const response = new Subject<User>();
      users.setWhatsAppConsent.mockReturnValue(response);

      toggle().click();
      await fixture.whenStable();
      expect(toggle().disabled).toBe(true);
      response.error(new HttpErrorResponse({ status: 0 }));
      // El catch corre después de que whenStable ya resolvió
      await new Promise((resolve) => setTimeout(resolve));
      await fixture.whenStable();

      expect(toggle().getAttribute('aria-checked')).toBe('false');
      expect(snackBar.open).toHaveBeenCalledTimes(1);
      expect(toggle().disabled).toBe(false);
    });
  });

  describe('password', () => {
    const fill = async (current: string, next: string, repeat = next) => {
      await type(input('current-password'), current);
      await type(input('new-password', 0), next);
      await type(input('new-password', 1), repeat);
    };

    it('changes the password and clears the form', async () => {
      await render();
      await fill('Vieja123!', 'NuevaClave123!');

      await submit(forms()[1]);

      expect(auth.changePassword).toHaveBeenCalledWith({
        currentPassword: 'Vieja123!',
        newPassword: 'NuevaClave123!',
      });
      expect(input('current-password').value).toBe('');
      expect(snackBar.open).toHaveBeenCalledWith('Contraseña actualizada', undefined, {
        duration: 3000,
      });
    });

    it('requires the new password to be repeated and different from the current one', async () => {
      await render();
      await fill('Vieja123!', 'Vieja123!', 'Otra123!');

      await submit(forms()[1]);

      expect(auth.changePassword).not.toHaveBeenCalled();
      expect(el.textContent).toContain('Debe ser distinta de la actual');
      expect(el.textContent).toContain('Las contraseñas no coinciden');
    });

    it('shows a wrong current password on its field', async () => {
      await render();
      auth.changePassword.mockReturnValue(
        throwError(
          () => new HttpErrorResponse({ status: 400, error: { detail: 'Incorrect password.' } }),
        ),
      );
      await fill('Equivocada1!', 'NuevaClave123!');

      await submit(forms()[1]);

      expect(el.querySelector('[role=alert]')).toBeNull();
      expect(el.textContent).toContain('La contraseña actual no es correcta.');
    });
  });

  it('offers to retry when the user could not be loaded', async () => {
    await render(null);
    auth.loadCurrentUser.mockReturnValue(of(user()));

    expect(el.textContent).toContain('No se pudieron cargar tus datos.');
    el.querySelector<HTMLButtonElement>('.state button')!.click();
    await fixture.whenStable();

    expect(auth.loadCurrentUser).toHaveBeenCalled();
  });
});
