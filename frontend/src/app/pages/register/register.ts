import { BreakpointObserver } from '@angular/cdk/layout';
import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  email,
  form,
  FormField,
  FormSubmitOptions,
  maxDate,
  maxLength,
  minDate,
  minLength,
  pattern,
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
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom, map } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { RegisterRequest } from '../../types/auth.type';
import { Gender, GENDER_OPTIONS } from '../../types/user.type';
import { toAuthError } from '../../utils/auth-errors';
import { addressRules, toUnit } from '../../utils/address';
import { MIN_BIRTH_DATE, provideSpanishDates, startOfToday, toIsoDate } from '../../utils/dates';
import { DateMask } from '../../utils/date-mask';
import {
  composePhoneNumber,
  DEFAULT_PHONE_COUNTRY,
  findPhoneCountry,
  PHONE_AREA_MAX,
  PHONE_COUNTRIES,
  PHONE_NATIONAL_MAX,
  validatePhoneParts,
} from '../../utils/phone';
import { personNameRule } from '../../utils/safe-text';
import { EMAIL_WITH_DOMAIN, PASSWORD_RULES, USER_LIMITS as L } from '../../utils/validation';

type RegisterModel = Omit<RegisterRequest, 'birthDate' | 'gender' | 'phoneNumber' | 'unit'> & {
  confirmPassword: string;
  /** Vacío = sin departamento. */
  unit: string;
  birthDate: Date | null;
  gender: Gender | '';
  phoneCountry: string;
  phoneArea: string;
  /** Número sin código de área ni 15. */
  phoneLocal: string;
};
type Step = 1 | 2;

const STEP_1_FIELDS = ['email', 'password', 'confirmPassword'] as const;

/** Mensajes para los errores de validación del datepicker (no traen mensaje propio). */
const DATE_ERROR_MESSAGES: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
  matDatepickerMax: 'La fecha no puede ser futura',
  matDatepickerMin: 'Revisa el año',
};

@Component({
  selector: 'app-register',
  imports: [
    FormField,
    RouterLink,
    MatButtonModule,
    DateMask,
    MatDatepickerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  // Proveedores de fechas a nivel de componente: en la raíz arrastrarían el datepicker al bundle inicial.
  providers: [provideSpanishDates()],
  templateUrl: './register.html',
  styleUrls: ['../auth-form.scss', './register.scss'],
})
export class Register {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);

  protected readonly passwordRules = PASSWORD_RULES;
  protected readonly phoneCountries = PHONE_COUNTRIES;
  protected readonly genderOptions = GENDER_OPTIONS;
  protected readonly today = startOfToday();
  protected readonly minBirthDate = MIN_BIRTH_DATE;
  /** El calendario abre en la vista de años, alrededor de hace 30 años. */
  protected readonly birthDateStartAt = new Date(this.today.getFullYear() - 30, 0, 1);
  /** En móvil el calendario se abre como diálogo a pantalla completa. */
  private readonly stepContainer = viewChild<ElementRef<HTMLElement>>('stepContainer');
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly step = signal<Step>(1);
  /** Clase de animate.enter según la dirección del cambio de paso. */
  protected readonly stepEnterClass = signal('enter-fade-up');
  protected readonly error = signal<string | null>(null);
  protected readonly showPassword = signal(false);

  protected readonly model = signal<RegisterModel>({
    email: '',
    password: '',
    confirmPassword: '',
    firstName: '',
    lastName: '',
    phoneCountry: DEFAULT_PHONE_COUNTRY,
    phoneArea: '',
    phoneLocal: '',
    street: '',
    streetNumber: '',
    unit: '',
    city: '',
    birthDate: null,
    gender: '',
    acceptPrivacyPolicy: false,
  });

  protected readonly registerForm = form(this.model, (path) => {
    required(path.email, { message: 'Introduce tu email' });
    email(path.email, { message: 'Introduce un email válido' });
    pattern(path.email, EMAIL_WITH_DOMAIN, {
      message: 'Revisa el email: falta el dominio completo (p. ej. @gmail.com)',
    });
    maxLength(path.email, L.email.max, { message: `Máximo ${L.email.max} caracteres` });

    required(path.password, { message: 'Crea una contraseña' });
    maxLength(path.password, L.password.max, { message: `Máximo ${L.password.max} caracteres` });
    validate(path.password, ({ value }) =>
      value() && PASSWORD_RULES.some((rule) => !rule.test(value()))
        ? { kind: 'passwordRules', message: 'La contraseña no cumple los requisitos' }
        : undefined,
    );

    required(path.confirmPassword, { message: 'Repite la contraseña' });
    validate(path.confirmPassword, ({ value, valueOf }) =>
      value() && value() !== valueOf(path.password)
        ? { kind: 'passwordMismatch', message: 'Las contraseñas no coinciden' }
        : undefined,
    );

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

    validate(path.acceptPrivacyPolicy, ({ value }) =>
      value()
        ? undefined
        : { kind: 'privacyPolicy', message: 'Para crear la cuenta tienes que aceptarlas' },
    );
  });

  protected readonly submitting = computed(() => this.registerForm().submitting());
  protected readonly passwordChecks = computed(() => {
    const password = this.model().password;
    return PASSWORD_RULES.map((rule) => ({ ...rule, ok: rule.test(password) }));
  });
  protected readonly selectedCountry = computed(() => findPhoneCountry(this.model().phoneCountry));
  protected readonly birthDateError = computed(() => {
    const error = this.registerForm.birthDate().errors()[0];
    if (!error) return '';
    return error.message ?? DATE_ERROR_MESSAGES[error.kind] ?? 'Fecha no válida';
  });

  private readonly submission: FormSubmitOptions<unknown, RegisterModel> = {
    action: async () => {
      this.error.set(null);
      const request = this.toRequest(this.model());

      try {
        await firstValueFrom(this.authService.register(request));
      } catch (error) {
        const authError = toAuthError(error, 'register');
        if (authError.emailTaken) {
          this.goToStep(1, 'email');
          return {
            kind: 'emailTaken',
            message: authError.message,
            fieldTree: this.registerForm.email,
          };
        }
        this.error.set(authError.message);
        return undefined;
      }

      // Registro confirmado automáticamente: se inicia sesión con las mismas credenciales.
      // Si ese login fallase, la cuenta ya existe: se envía al usuario a /login para reintentar.
      try {
        await firstValueFrom(
          this.authService.login({ email: request.email, password: request.password }),
        );
      } catch {
        await this.router.navigate(['/login']);
        return undefined;
      }
      // Recién registrado: el próximo paso es hacerse socio
      await this.router.navigateByUrl('/membership?bienvenida=true');
      return undefined;
    },
    onInvalid: (field) => {
      const firstInvalidStep1 = STEP_1_FIELDS.find((key) => this.registerForm[key]().invalid());
      if (firstInvalidStep1) {
        this.goToStep(1, firstInvalidStep1);
        return;
      }
      field().errorSummary()[0]?.fieldTree().focusBoundControl();
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.step() === 1) {
      this.continue();
      return;
    }
    void submit(this.registerForm, this.submission);
  }

  /** Valida solo los campos del paso 1 antes de avanzar. */
  protected continue(): void {
    for (const key of STEP_1_FIELDS) this.registerForm[key]().markAsTouched();

    const firstInvalid = STEP_1_FIELDS.find((key) => this.registerForm[key]().invalid());
    if (firstInvalid) {
      this.registerForm[firstInvalid]().focusBoundControl();
      return;
    }
    this.goToStep(2, 'firstName');
  }

  protected back(): void {
    this.goToStep(1, 'email');
  }

  private toRequest(model: RegisterModel): RegisterRequest {
    const {
      confirmPassword: _,
      phoneCountry,
      phoneArea,
      phoneLocal,
      birthDate,
      gender,
      unit,
      ...rest
    } = model;
    return {
      ...rest,
      unit: toUnit(unit),
      phoneNumber: composePhoneNumber(phoneCountry, phoneArea, phoneLocal),
      birthDate: toIsoDate(birthDate!),
      gender: gender as Gender,
    };
  }

  private goToStep(step: Step, focus: keyof RegisterModel): void {
    if (this.step() !== step) {
      this.stepEnterClass.set(step > this.step() ? 'enter-slide-right' : 'enter-slide-left');
      this.step.set(step);
    }
    afterNextRender(
      () => {
        // En el celular, al llegar al paso 2 el foco va al paso y no al primer campo: así no se abre el teclado
        // sin que la persona lo pida, ni "Nombre" queda en rojo si empieza por otro campo.
        const container = this.stepContainer()?.nativeElement;
        if (step === 2 && this.isHandset() && container) container.focus();
        else this.registerForm[focus]().focusBoundControl();
      },
      { injector: this.injector },
    );
  }
}
