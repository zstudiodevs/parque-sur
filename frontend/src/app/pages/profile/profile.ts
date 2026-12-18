import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  form,
  FormField,
  FormSubmitOptions,
  maxDate,
  maxLength,
  minDate,
  minLength,
  required,
  submit,
  validate,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { RouterLink } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { firstValueFrom, map } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { UsersService } from '../../services/users.service';
import { AuthStore } from '../../stores/auth.store';
import { Gender, GENDER_OPTIONS, UpdateProfileRequest, User } from '../../types/user.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { toAuthError } from '../../utils/auth-errors';
import { addressRules, toUnit } from '../../utils/address';
import {
  DATE_LOCALE,
  fromIsoDate,
  MIN_BIRTH_DATE,
  provideSpanishDates,
  startOfToday,
  toIsoDate,
} from '../../utils/dates';
import { DateMask } from '../../utils/date-mask';
import {
  composePhoneNumber,
  DEFAULT_PHONE_COUNTRY,
  findPhoneCountry,
  formatPhoneNumber,
  PHONE_AREA_MAX,
  PHONE_COUNTRIES,
  PHONE_NATIONAL_MAX,
  splitPhoneNumber,
  validatePhoneParts,
} from '../../utils/phone';
import { parseUtc } from '../../utils/relative-time';
import { personNameRule } from '../../utils/safe-text';
import { PASSWORD_RULES, USER_LIMITS as L } from '../../utils/validation';

interface ProfileModel {
  firstName: string;
  lastName: string;
  street: string;
  streetNumber: string;
  /** Vacío = sin departamento. */
  unit: string;
  city: string;
  birthDate: Date | null;
  gender: Gender | '';
  phoneCountry: string;
  phoneArea: string;
  /** Número sin código de área ni 15. */
  phoneLocal: string;
}

interface PasswordModel {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}

const EMPTY_PASSWORD: PasswordModel = { currentPassword: '', newPassword: '', confirmPassword: '' };

/** Mensajes para los errores de validación del datepicker (no traen mensaje propio). */
const DATE_ERROR_MESSAGES: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
  matDatepickerMax: 'La fecha no puede ser futura',
  matDatepickerMin: 'Revisa el año',
};

/**
 * "Mi perfil": editar los datos personales (`PUT /api/Users/me`; el email no se puede cambiar), aceptar o retirar los
 * avisos por WhatsApp (se guarda al tocar el interruptor) y cambiar la contraseña.
 * Tras cambiar la contraseña, `AuthService.changePassword` vuelve a iniciar sesión con la nueva.
 */
@Component({
  selector: 'app-profile',
  imports: [
    FormField,
    MatButtonModule,
    DateMask,
    MatDatepickerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatSlideToggleModule,
    RouterLink,
  ],
  // Proveedores de fechas a nivel de componente: en la raíz arrastrarían el datepicker al bundle inicial.
  providers: [provideSpanishDates()],
  templateUrl: './profile.html',
  styleUrls: ['../page.scss', './profile.scss'],
})
export class Profile {
  private readonly authService = inject(AuthService);
  private readonly usersService = inject(UsersService);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly store = inject(AuthStore);

  protected readonly passwordRules = PASSWORD_RULES;
  protected readonly phoneCountries = PHONE_COUNTRIES;
  protected readonly genderOptions = GENDER_OPTIONS;
  protected readonly today = startOfToday();
  protected readonly minBirthDate = MIN_BIRTH_DATE;
  /** En móvil el calendario se abre como diálogo a pantalla completa. */
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  // ---- Datos personales ----

  protected readonly profileError = signal<string | null>(null);
  protected readonly loadingUser = signal(false);

  /** Se reinicia con los datos del usuario cada vez que cambian en el store (p. ej. tras guardar). */
  protected readonly profileModel = linkedSignal<ProfileModel>(() =>
    toProfileModel(this.store.user()),
  );

  protected readonly profileForm = form(this.profileModel, (path) => {
    for (const key of ['firstName', 'lastName'] as const) {
      const label = { firstName: 'tu nombre', lastName: 'tus apellidos' }[key];
      required(path[key], { message: `Introduce ${label}` });
      minLength(path[key], L[key].min, { message: `Mínimo ${L[key].min} caracteres` });
      maxLength(path[key], L[key].max, { message: `Máximo ${L[key].max} caracteres` });
      personNameRule(path[key]);
    }

    addressRules(path);

    required(path.phoneCountry, { message: 'Elige un país' });
    required(path.phoneArea, {
      message: 'Requerido',
      when: ({ valueOf }) => !!findPhoneCountry(valueOf(path.phoneCountry))?.areaRequired,
    });
    required(path.phoneLocal, { message: 'Introduce tu número' });
    maxLength(path.phoneArea, PHONE_AREA_MAX, { message: `Máx. ${PHONE_AREA_MAX}` });
    maxLength(path.phoneLocal, PHONE_NATIONAL_MAX, { message: 'Muy largo' });
    validate(path.phoneArea, ({ value, valueOf }) => {
      const message = validatePhoneParts(
        valueOf(path.phoneCountry),
        value(),
        valueOf(path.phoneLocal),
      )?.area;
      return message ? { kind: 'phoneArea', message } : undefined;
    });
    validate(path.phoneLocal, ({ value, valueOf }) => {
      const message = validatePhoneParts(
        valueOf(path.phoneCountry),
        valueOf(path.phoneArea),
        value(),
      )?.number;
      return message ? { kind: 'phoneNumber', message } : undefined;
    });

    required(path.birthDate, { message: 'Introduce tu fecha de nacimiento' });
    maxDate(path.birthDate, this.today, { message: 'La fecha no puede ser futura' });
    minDate(path.birthDate, MIN_BIRTH_DATE, { message: 'Revisa el año' });

    required(path.gender, { message: 'Elige una opción' });
  });

  private readonly profileSubmission: FormSubmitOptions<unknown, ProfileModel> = {
    action: async () => {
      this.profileError.set(null);
      try {
        await firstValueFrom(
          this.usersService.updateProfile(toProfileRequest(this.profileModel())),
        );
      } catch (error) {
        this.profileError.set(toAuthError(error, 'profile').message);
        return undefined;
      }
      // El store ya tiene el usuario nuevo y el modelo se ha reiniciado con él: solo falta limpiar dirty/touched.
      this.profileForm().reset();
      this.snackBar.open('Datos guardados', undefined, { duration: 3000 });
      return undefined;
    },
    onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
  };

  protected readonly savingProfile = computed(() => this.profileForm().submitting());
  /** Cuenta anterior a la dirección por partes: la dirección vieja está en la calle y falta el número. */
  protected readonly addressToComplete = computed(() => this.store.user()?.streetNumber === null);
  protected readonly selectedCountry = computed(() =>
    findPhoneCountry(this.profileModel().phoneCountry),
  );
  protected readonly birthDateError = computed(() => {
    const error = this.profileForm.birthDate().errors()[0];
    if (!error) return '';
    return error.message ?? DATE_ERROR_MESSAGES[error.kind] ?? 'Fecha no válida';
  });

  protected onSubmitProfile(event: Event): void {
    event.preventDefault();
    void submit(this.profileForm, this.profileSubmission);
  }

  /** Descarta los cambios sin guardar. */
  protected discardProfile(): void {
    this.profileError.set(null);
    this.profileForm().reset(toProfileModel(this.store.user()));
  }

  /** Si al arrancar la API no respondió, el store tiene sesión pero no usuario: se reintenta la carga. */
  protected async retryLoadUser(): Promise<void> {
    this.loadingUser.set(true);
    try {
      await firstValueFrom(this.authService.loadCurrentUser());
    } catch {
      this.snackBar.open('No se pudieron cargar tus datos', undefined, { duration: 4000 });
    } finally {
      this.loadingUser.set(false);
    }
  }

  // ---- Contraseña ----

  protected readonly passwordError = signal<string | null>(null);
  protected readonly showPassword = signal(false);
  protected readonly passwordModel = signal<PasswordModel>({ ...EMPTY_PASSWORD });

  protected readonly passwordForm = form(this.passwordModel, (path) => {
    required(path.currentPassword, { message: 'Introduce tu contraseña actual' });

    required(path.newPassword, { message: 'Crea una contraseña nueva' });
    maxLength(path.newPassword, L.password.max, { message: `Máximo ${L.password.max} caracteres` });
    validate(path.newPassword, ({ value }) =>
      value() && PASSWORD_RULES.some((rule) => !rule.test(value()))
        ? { kind: 'passwordRules', message: 'La contraseña no cumple los requisitos' }
        : undefined,
    );
    validate(path.newPassword, ({ value, valueOf }) =>
      value() && value() === valueOf(path.currentPassword)
        ? { kind: 'samePassword', message: 'Debe ser distinta de la actual' }
        : undefined,
    );

    required(path.confirmPassword, { message: 'Repite la contraseña nueva' });
    validate(path.confirmPassword, ({ value, valueOf }) =>
      value() && value() !== valueOf(path.newPassword)
        ? { kind: 'passwordMismatch', message: 'Las contraseñas no coinciden' }
        : undefined,
    );
  });

  private readonly passwordSubmission: FormSubmitOptions<unknown, PasswordModel> = {
    action: async () => {
      this.passwordError.set(null);
      const { currentPassword, newPassword } = this.passwordModel();
      try {
        await firstValueFrom(this.authService.changePassword({ currentPassword, newPassword }));
      } catch (error) {
        const authError = toAuthError(error, 'changePassword');
        if (authError.wrongPassword) {
          return {
            kind: 'wrongPassword',
            message: authError.message,
            fieldTree: this.passwordForm.currentPassword,
          };
        }
        this.passwordError.set(authError.message);
        return undefined;
      }
      this.passwordForm().reset({ ...EMPTY_PASSWORD });
      this.showPassword.set(false);
      this.snackBar.open('Contraseña actualizada', undefined, { duration: 3000 });
      return undefined;
    },
    onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
  };

  protected readonly savingPassword = computed(() => this.passwordForm().submitting());
  protected readonly passwordChecks = computed(() => {
    const password = this.passwordModel().newPassword;
    return PASSWORD_RULES.map((rule) => ({ ...rule, ok: rule.test(password) }));
  });

  protected onSubmitPassword(event: Event): void {
    event.preventDefault();
    void submit(this.passwordForm, this.passwordSubmission);
  }

  // --- Avisos por WhatsApp ------------------------------------------------------------------------

  protected readonly formatPhone = formatPhoneNumber;
  /** Lo que muestra el interruptor: sigue al usuario guardado y vuelve atrás si guardar falla. */
  protected readonly whatsAppConsent = linkedSignal(() => !!this.store.user()?.whatsAppConsentAt);
  protected readonly savingConsent = signal(false);

  protected async setWhatsAppConsent(consent: boolean): Promise<void> {
    this.whatsAppConsent.set(consent);
    this.savingConsent.set(true);
    try {
      await firstValueFrom(this.usersService.setWhatsAppConsent(consent));
      this.snackBar.open(
        consent
          ? 'Vas a recibir los avisos por WhatsApp'
          : 'Ya no vas a recibir avisos por WhatsApp',
        'Cerrar',
        { duration: 4000 },
      );
    } catch (error) {
      this.whatsAppConsent.set(!consent);
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
    } finally {
      this.savingConsent.set(false);
    }
  }

  /** Un instante UTC de la API como fecha local ("30/10/2026"). */
  protected formatInstant(iso: string): string {
    return parseUtc(iso).toLocaleDateString(DATE_LOCALE);
  }
}

function toProfileModel(user: User | null): ProfileModel {
  const phone = user
    ? splitPhoneNumber(user.phoneNumber)
    : { country: DEFAULT_PHONE_COUNTRY, area: '', number: '' };
  return {
    firstName: user?.firstName ?? '',
    lastName: user?.lastName ?? '',
    street: user?.street ?? '',
    streetNumber: user?.streetNumber ?? '',
    unit: user?.unit ?? '',
    city: user?.city ?? '',
    birthDate: user ? fromIsoDate(user.birthDate) : null,
    gender: user?.gender ?? '',
    phoneCountry: phone.country,
    phoneArea: phone.area,
    phoneLocal: phone.number,
  };
}

function toProfileRequest(model: ProfileModel): UpdateProfileRequest {
  const { phoneCountry, phoneArea, phoneLocal, birthDate, gender, unit, ...rest } = model;
  return {
    ...rest,
    unit: toUnit(unit),
    phoneNumber: composePhoneNumber(phoneCountry, phoneArea, phoneLocal),
    birthDate: toIsoDate(birthDate!),
    gender: gender as Gender,
  };
}
