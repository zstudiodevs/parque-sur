import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, computed, effect, inject, input, untracked } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, filter, Observable, of, switchMap, throwError } from 'rxjs';
import { confirm } from '../../components/confirm-dialog/confirm-dialog';
import {
  AccountMemberDialog,
  AccountMemberDialogData,
} from '../../components/membership/account-member-dialog';
import { EnrollDialog, EnrollDialogData } from '../../components/membership/enroll-dialog';
import { MembershipAccount } from '../../components/billing/membership-account';
import { FeeBreakdown } from '../../components/membership/fee-breakdown';
import { EnrollmentAction, MemberList } from '../../components/membership/member-list';
import { MinorDialog, MinorDialogData } from '../../components/membership/minor-dialog';
import { SportsCatalog } from '../../components/membership/sports-catalog';
import { EnrollmentsService } from '../../services/enrollments.service';
import { MembershipsService } from '../../services/memberships.service';
import { PlansService } from '../../services/plans.service';
import { SportsService } from '../../services/sports.service';
import { AuthStore } from '../../stores/auth.store';
import { OnboardingStore } from '../../stores/onboarding.store';
import { Member, Membership, Plan } from '../../types/membership.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { formatIsoDate } from '../../utils/dates';
import {
  ageFrom,
  describePlan,
  formatMemberNumber,
  holderOf,
  isLivingEnrollment,
  isLivingMembership,
  MEMBERSHIP_STATUS,
  PLAN_KIND_LABELS,
} from '../../utils/membership';
import { formatMoney } from '../../utils/money';
import { enrollableMembers, onboardingStep } from '../../utils/onboarding';
import { isTrue } from '../../utils/query-params';
import { MEMBERSHIP_LIMITS } from '../../utils/validation';

/**
 * "Mi afiliación": solicitar ser socio (queda pendiente de aprobación), ver el estado, la cuota con su detalle y el
 * número de socio; si es titular de un grupo familiar, sumar o quitar miembros; e inscribir a deportes (el titular, a
 * cualquiera del grupo; cada socio con cuenta, a sí mismo), que también queda pendiente de aprobación.
 *
 * Guía el recorrido del socio: sin afiliación muestra también los deportes del club (y, al llegar del registro con
 * `?bienvenida=true`, un saludo); siendo socio sin inscripciones, destaca los deportes y "Inscribirme" (con
 * `?inscribir=true`, el enlace del inicio y del aviso de aprobación, abre directamente el diálogo si hay un solo
 * miembro para inscribir). Cada cambio se pasa a `OnboardingStore`.
 */
@Component({
  selector: 'app-my-membership',
  imports: [
    FeeBreakdown,
    MembershipAccount,
    MemberList,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatProgressSpinnerModule,
    SportsCatalog,
  ],
  templateUrl: './my-membership.html',
  styleUrls: ['../page.scss', './my-membership.scss'],
})
export class MyMembership {
  private readonly membershipsService = inject(MembershipsService);
  private readonly enrollmentsService = inject(EnrollmentsService);
  private readonly plansService = inject(PlansService);
  private readonly authStore = inject(AuthStore);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly sportsService = inject(SportsService);
  private readonly onboarding = inject(OnboardingStore);

  /** Llega recién registrado: se le da la bienvenida. */
  readonly welcomeParam = input<string>(undefined, { alias: 'bienvenida' });
  /** Llega para inscribirse (tarjeta del inicio, aviso de aprobación). */
  readonly enrollParam = input<string>(undefined, { alias: 'inscribir' });
  protected readonly firstName = computed(() => this.authStore.user()?.firstName ?? '');

  protected readonly formatMoney = formatMoney;
  protected readonly formatIsoDate = formatIsoDate;
  protected readonly formatMemberNumber = formatMemberNumber;
  protected readonly planKindLabels = PLAN_KIND_LABELS;
  protected readonly describePlan = describePlan;
  protected readonly membershipStatus = MEMBERSHIP_STATUS;
  protected readonly familyHolderMinAge = MEMBERSHIP_LIMITS.familyHolderMinAge;

  /** La afiliación del usuario; `null` si nunca tuvo (la API responde 404). */
  protected readonly membership = rxResource<Membership | null, unknown>({
    stream: () =>
      this.membershipsService
        .getMine()
        .pipe(
          catchError((error: unknown) =>
            error instanceof HttpErrorResponse && error.status === HttpStatusCode.NotFound
              ? of(null)
              : throwError(() => error),
          ),
        ),
  });
  protected readonly plans = rxResource({ stream: () => this.plansService.getPlans() });

  protected readonly errorMessage = computed(() => {
    const error = this.membership.error();
    return error ? toApiErrorMessage(error) : null;
  });

  /** Viva = pendiente, activa o suspendida. Si no, se ofrece solicitar una nueva. */
  protected readonly current = computed(() => {
    const membership = this.membership.hasValue() ? this.membership.value() : null;
    return membership && isLivingMembership(membership.status) ? membership : null;
  });
  /** La última afiliación terminada (rechazada, retirada o cancelada), para explicar por qué no hay una viva. */
  protected readonly previous = computed(() => {
    const membership = this.membership.hasValue() ? this.membership.value() : null;
    return membership && !isLivingMembership(membership.status) ? membership : null;
  });

  protected readonly userId = computed(() => this.authStore.user()?.id ?? null);
  protected readonly me = computed(() => {
    const userId = this.userId();
    return this.current()?.members.find((m) => m.userId === userId) ?? null;
  });
  /** A quiénes puede inscribir: el titular, a cualquier miembro activo; los demás, a sí mismos. */
  protected readonly enrollableMembers = computed(() =>
    enrollableMembers(this.current(), this.userId()),
  );
  /** Paso del recorrido del socio (`null` mientras carga). */
  protected readonly step = computed(() =>
    this.membership.hasValue() ? onboardingStep(this.membership.value(), this.userId()) : null,
  );
  /** Recién registrado y todavía sin afiliación. */
  protected readonly showWelcome = computed(
    () => isTrue(this.welcomeParam()) && this.step() === 'request',
  );

  /** Deportes del club, para quien todavía no es socio o no se inscribió a ninguno. */
  protected readonly sports = rxResource({
    params: () => {
      const step = this.step();
      return step === 'request' || step === 'enroll' ? true : undefined;
    },
    stream: () => this.sportsService.getSports(),
  });

  /** El diálogo de inscripción se abre solo una vez por visita. */
  private enrollDialogOpened = false;

  constructor() {
    // El inicio y la navegación muestran el próximo paso según esta afiliación
    effect(() => {
      if (this.membership.hasValue()) {
        const membership = this.membership.value();
        untracked(() => this.onboarding.set(membership));
      }
    });
    // ?inscribir=true con un solo miembro para inscribir: directo al diálogo
    effect(() => {
      const membership = this.current();
      const members = this.enrollableMembers();
      if (
        this.enrollDialogOpened ||
        !isTrue(this.enrollParam()) ||
        this.step() !== 'enroll' ||
        !membership ||
        members.length !== 1
      ) {
        return;
      }
      this.enrollDialogOpened = true;
      untracked(() => this.enroll(membership, members[0]));
    });
  }
  protected readonly isHolder = computed(() => !!this.me()?.isHolder);
  protected readonly holderName = computed(() => {
    const membership = this.current();
    if (!membership) return '';
    const holder = holderOf(membership);
    return `${holder.firstName} ${holder.lastName}`;
  });
  protected readonly isFamily = computed(() => this.current()?.plan.kind === 'Family');
  /** El titular puede sumar miembros mientras la afiliación está pendiente o activa. */
  protected readonly canAddMembers = computed(() => {
    const membership = this.current();
    return (
      this.isHolder() &&
      this.isFamily() &&
      (membership?.status === 'Pending' || membership?.status === 'Active')
    );
  });

  protected readonly userAge = computed(() => {
    const birthDate = this.authStore.user()?.birthDate;
    return birthDate ? ageFrom(birthDate) : null;
  });

  /** Un plan familiar exige titular mayor de edad. */
  protected canRequest(plan: Plan): boolean {
    const age = this.userAge();
    return plan.kind !== 'Family' || (age !== null && age >= MEMBERSHIP_LIMITS.familyHolderMinAge);
  }

  protected request(plan: Plan): void {
    const fee = plan.currentFee ? ` por ${formatMoney(plan.currentFee.amount)} al mes` : '';
    const requested$ = confirm(this.dialog, {
      title: `¿Solicitar el plan ${plan.name}?`,
      message: `Tu solicitud${fee} quedará pendiente hasta que el club la apruebe.`,
      confirmLabel: 'Solicitar',
    }).pipe(
      filter(Boolean),
      switchMap(() => this.membershipsService.requestMembership(plan.id)),
    );
    this.run(requested$, 'Solicitud enviada');
  }

  protected withdraw(): void {
    const withdrawn$ = confirm(this.dialog, {
      title: '¿Retirar la solicitud?',
      message: 'El club dejará de revisarla. Puedes volver a solicitar cuando quieras.',
      confirmLabel: 'Retirar',
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.membershipsService.withdrawMine()),
    );
    this.run(withdrawn$, 'Solicitud retirada');
  }

  protected addWithAccount(): void {
    this.dialog
      .open<AccountMemberDialog, AccountMemberDialogData, Membership>(AccountMemberDialog, {
        data: { save: (email) => this.membershipsService.addMyMemberWithAccount(email) },
      })
      .afterClosed()
      .subscribe((membership) => this.afterAdd(membership));
  }

  protected addMinor(): void {
    this.dialog
      .open<MinorDialog, MinorDialogData, Membership>(MinorDialog, {
        data: { save: (request) => this.membershipsService.addMyMinor(request) },
      })
      .afterClosed()
      .subscribe((membership) => this.afterAdd(membership));
  }

  protected remove(member: Member): void {
    const removed$ = confirm(this.dialog, {
      title: `¿Quitar a ${member.firstName} del grupo?`,
      message:
        'Dejará de ser socio con esta afiliación. Para volver a sumarlo, el club tendrá que aprobarlo de nuevo.',
      confirmLabel: 'Quitar',
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.membershipsService.removeMyMember(member.id)),
    );
    this.run(removed$, `${member.firstName} ya no está en el grupo`);
  }

  protected enroll(membership: Membership, member: Member): void {
    this.dialog
      .open<EnrollDialog, EnrollDialogData, Membership>(EnrollDialog, {
        data: {
          member,
          excludedSportIds: member.enrollments
            .filter((e) => isLivingEnrollment(e.status))
            .map((e) => e.sportId),
          save: (categoryId) => this.enrollmentsService.enrollMine(member.id, categoryId),
        },
      })
      .afterClosed()
      .subscribe((updated) => {
        if (!updated) return;
        this.membership.set(updated);
        this.snackBar.open('Inscripción enviada: el club la revisará.', undefined, {
          duration: 4000,
        });
      });
  }

  protected endEnrollment({ member, enrollment }: EnrollmentAction): void {
    const pending = enrollment.status === 'Pending';
    const ended$ = confirm(this.dialog, {
      title: pending
        ? '¿Retirar la solicitud?'
        : `¿Dar de baja a ${member.firstName} de ${enrollment.sportName}?`,
      message: pending
        ? `Se retirará la inscripción de ${member.firstName} a ${enrollment.sportName}.`
        : 'Dejará de sumarse a la cuota desde ahora. Para volver tendrá que inscribirse de nuevo.',
      confirmLabel: pending ? 'Retirar' : 'Dar de baja',
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.enrollmentsService.endMine(enrollment.id)),
    );
    this.run(ended$, pending ? 'Solicitud retirada' : 'Baja registrada');
  }

  private afterAdd(membership: Membership | undefined): void {
    if (!membership) return;
    this.membership.set(membership);
    const pending =
      membership.status === 'Active' ? ' Queda pendiente hasta que el club lo apruebe.' : '';
    this.snackBar.open(`Miembro sumado.${pending}`, undefined, { duration: 4000 });
  }

  private run(action$: Observable<Membership>, successMessage: string): void {
    action$.subscribe({
      next: (membership) => {
        this.membership.set(membership);
        this.snackBar.open(successMessage, undefined, { duration: 3000 });
      },
      error: (error) => this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 6000 }),
    });
  }
}
