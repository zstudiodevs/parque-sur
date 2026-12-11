import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { filter, Observable, switchMap } from 'rxjs';
import { confirm, ConfirmDialogData } from '../../../components/confirm-dialog/confirm-dialog';
import {
  AccountMemberDialog,
  AccountMemberDialogData,
} from '../../../components/membership/account-member-dialog';
import { EnrollDialog, EnrollDialogData } from '../../../components/membership/enroll-dialog';
import { MembershipAccount } from '../../../components/billing/membership-account';
import { FeeBreakdown } from '../../../components/membership/fee-breakdown';
import { EnrollmentAction, MemberList } from '../../../components/membership/member-list';
import { MinorDialog, MinorDialogData } from '../../../components/membership/minor-dialog';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { MembershipsService } from '../../../services/memberships.service';
import { Member, Membership } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatIsoDate } from '../../../utils/dates';
import {
  ageFrom,
  describePlan,
  formatMemberNumber,
  holderOf,
  isLivingEnrollment,
  MEMBERSHIP_STATUS,
} from '../../../utils/membership';
import { formatMoney } from '../../../utils/money';
import {
  ApproveMembershipDialog,
  ApproveMembershipDialogData,
} from '../dialogs/approve-membership-dialog';
import { ChangePlanDialog, ChangePlanDialogData } from '../dialogs/change-plan-dialog';
import { RejectDialog, RejectDialogData } from '../dialogs/reject-dialog';

/**
 * Administración de una afiliación: revisar la solicitud, cambiar su estado y gestionar sus miembros y sus
 * inscripciones a deportes (las altas del Admin nacen aprobadas).
 */
@Component({
  selector: 'app-membership-detail',
  imports: [
    RouterLink,
    FeeBreakdown,
    MembershipAccount,
    MemberList,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './membership-detail.html',
  styleUrls: ['../../page.scss', '../sport-detail/sport-detail.scss', './membership-detail.scss'],
})
export class MembershipDetail {
  private readonly membershipsService = inject(MembershipsService);
  private readonly enrollmentsService = inject(EnrollmentsService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** Parámetro de ruta `:id` (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly formatMoney = formatMoney;
  protected readonly formatDate = (iso: string) => formatIsoDate(iso.slice(0, 10));
  protected readonly formatMemberNumber = formatMemberNumber;
  protected readonly ageFrom = ageFrom;
  protected readonly membershipStatus = MEMBERSHIP_STATUS;
  protected readonly describePlan = describePlan;

  protected readonly membership = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.membershipsService.get(params),
  });

  protected readonly errorMessage = computed(() => {
    const error = this.membership.error();
    return error ? toApiErrorMessage(error) : null;
  });
  protected readonly holder = computed(() =>
    this.membership.hasValue() ? holderOf(this.membership.value()) : null,
  );
  /** Se pueden sumar miembros a un grupo familiar pendiente o activo (en uno activo entran aprobados). */
  protected readonly canAddMembers = computed(() => {
    const membership = this.membership.hasValue() ? this.membership.value() : null;
    return (
      membership?.plan.kind === 'Family' &&
      (membership.status === 'Pending' || membership.status === 'Active')
    );
  });

  protected approve(membership: Membership): void {
    this.dialog
      .open<ApproveMembershipDialog, ApproveMembershipDialogData, Membership>(
        ApproveMembershipDialog,
        {
          data: { membership },
        },
      )
      .afterClosed()
      .subscribe((approved) => this.updated(approved, 'Afiliación aprobada'));
  }

  protected reject(membership: Membership): void {
    this.dialog
      .open<RejectDialog<Membership>, RejectDialogData<Membership>, Membership>(RejectDialog, {
        data: {
          title: 'Rechazar solicitud',
          hint: 'El socio verá el motivo en "Mi afiliación" y podrá volver a solicitar.',
          save: (reason) => this.membershipsService.reject(membership.id, reason),
        },
      })
      .afterClosed()
      .subscribe((rejected) => this.updated(rejected, 'Solicitud rechazada'));
  }

  /** Pasa la afiliación activa o suspendida a otro plan (p. ej. uno bonificado). */
  protected changePlan(membership: Membership): void {
    this.dialog
      .open<ChangePlanDialog, ChangePlanDialogData, Membership>(ChangePlanDialog, {
        data: { membership },
      })
      .afterClosed()
      .subscribe((changed) => this.updated(changed, `Plan cambiado a ${changed?.plan.name}`));
  }

  // --- Inscripciones -----------------------------------------------------------------------------

  /** Alta de una inscripción por el Admin: nace activa. */
  protected enroll(membership: Membership, member: Member): void {
    this.dialog
      .open<EnrollDialog, EnrollDialogData, Membership>(EnrollDialog, {
        data: {
          member,
          excludedSportIds: member.enrollments
            .filter((e) => isLivingEnrollment(e.status))
            .map((e) => e.sportId),
          save: (categoryId) =>
            this.enrollmentsService.enroll(membership.id, member.id, categoryId),
        },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, `${member.firstName} inscripto`));
  }

  protected approveEnrollment(
    membership: Membership,
    { member, enrollment }: EnrollmentAction,
  ): void {
    this.run(
      this.enrollmentsService.approve(membership.id, enrollment.id),
      `${member.firstName} inscripto en ${enrollment.sportName}`,
    );
  }

  protected rejectEnrollment(
    membership: Membership,
    { member, enrollment }: EnrollmentAction,
  ): void {
    this.dialog
      .open<RejectDialog<Membership>, RejectDialogData<Membership>, Membership>(RejectDialog, {
        data: {
          title: `Rechazar ${enrollment.sportName} de ${member.firstName}`,
          hint: 'El socio verá el motivo junto a la inscripción.',
          save: (reason) => this.enrollmentsService.reject(membership.id, enrollment.id, reason),
        },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, 'Inscripción rechazada'));
  }

  protected changeCategory(membership: Membership, { member, enrollment }: EnrollmentAction): void {
    this.dialog
      .open<EnrollDialog, EnrollDialogData, Membership>(EnrollDialog, {
        data: {
          member,
          change: { sportId: enrollment.sportId, categoryId: enrollment.categoryId },
          save: (categoryId) =>
            this.enrollmentsService.changeCategory(membership.id, enrollment.id, categoryId),
        },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, 'Categoría cambiada'));
  }

  protected bonifyEnrollment(
    membership: Membership,
    { member, enrollment }: EnrollmentAction,
  ): void {
    this.confirmThen(
      {
        title: `¿Bonificar ${enrollment.sportName} de ${member.firstName}?`,
        message:
          'El arancel deja de cobrarse desde la próxima cuota que se genere' +
          (membership.plan.isBonified ? '. ' : '; la cuota social se sigue cobrando. ') +
          'Las cuotas ya emitidas no cambian: para corregirlas, anúlalas y vuelve a generarlas. Avisaremos al titular.',
        confirmLabel: 'Bonificar',
      },
      () => this.enrollmentsService.bonify(membership.id, enrollment.id),
      `Arancel de ${enrollment.sportName} bonificado`,
    );
  }

  protected unbonifyEnrollment(
    membership: Membership,
    { member, enrollment }: EnrollmentAction,
  ): void {
    this.confirmThen(
      {
        title: `¿Quitar la bonificación de ${enrollment.sportName} de ${member.firstName}?`,
        message:
          'El arancel vuelve a cobrarse desde la próxima cuota que se genere. Avisaremos al titular.',
        confirmLabel: 'Quitar bonificación',
      },
      () => this.enrollmentsService.unbonify(membership.id, enrollment.id),
      `${enrollment.sportName} vuelve a cobrarse`,
    );
  }

  protected endEnrollment(membership: Membership, { member, enrollment }: EnrollmentAction): void {
    this.confirmThen(
      {
        title: `¿Dar de baja a ${member.firstName} de ${enrollment.sportName}?`,
        message: 'Deja de sumarse a la cuota desde ahora.',
        confirmLabel: 'Dar de baja',
        danger: true,
      },
      () => this.enrollmentsService.end(membership.id, enrollment.id),
      'Baja registrada',
    );
  }

  protected suspend(membership: Membership): void {
    this.confirmThen(
      {
        title: '¿Suspender la afiliación?',
        message:
          'Sus miembros siguen en el grupo, pero la afiliación queda en pausa hasta que la reactives.',
        confirmLabel: 'Suspender',
        danger: true,
      },
      () => this.membershipsService.suspend(membership.id),
      'Afiliación suspendida',
    );
  }

  protected reactivate(membership: Membership): void {
    this.run(this.membershipsService.reactivate(membership.id), 'Afiliación reactivada');
  }

  protected cancel(membership: Membership): void {
    this.confirmThen(
      {
        title: '¿Cancelar la afiliación?',
        message:
          'Todos sus miembros dejarán de ser socios con ella. No se puede deshacer: para volver, tendrán que solicitar una nueva.',
        confirmLabel: 'Cancelar afiliación',
        danger: true,
      },
      () => this.membershipsService.cancel(membership.id),
      'Afiliación cancelada',
    );
  }

  protected addWithAccount(membership: Membership): void {
    this.dialog
      .open<AccountMemberDialog, AccountMemberDialogData, Membership>(AccountMemberDialog, {
        data: {
          save: (email) => this.membershipsService.addMemberWithAccount(membership.id, email),
        },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, 'Miembro sumado'));
  }

  protected addMinor(membership: Membership): void {
    this.dialog
      .open<MinorDialog, MinorDialogData, Membership>(MinorDialog, {
        data: { save: (request) => this.membershipsService.addMinor(membership.id, request) },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, 'Miembro sumado'));
  }

  protected approveMember(membership: Membership, member: Member): void {
    this.run(
      this.membershipsService.approveMember(membership.id, member.id),
      `${member.firstName} aprobado`,
    );
  }

  protected rejectMember(membership: Membership, member: Member): void {
    this.confirmThen(
      {
        title: `¿Rechazar a ${member.firstName}?`,
        message: 'No se sumará al grupo. El titular podrá volver a agregarlo.',
        confirmLabel: 'Rechazar',
        danger: true,
      },
      () => this.membershipsService.rejectMember(membership.id, member.id),
      `${member.firstName} rechazado`,
    );
  }

  protected removeMember(membership: Membership, member: Member): void {
    this.confirmThen(
      {
        title: `¿Quitar a ${member.firstName} del grupo?`,
        message: 'Dejará de ser socio con esta afiliación.',
        confirmLabel: 'Quitar',
        danger: true,
      },
      () => this.membershipsService.removeMember(membership.id, member.id),
      `${member.firstName} ya no está en el grupo`,
    );
  }

  private confirmThen(
    data: ConfirmDialogData,
    action: () => Observable<Membership>,
    successMessage: string,
  ): void {
    this.run(confirm(this.dialog, data).pipe(filter(Boolean), switchMap(action)), successMessage);
  }

  private updated(membership: Membership | undefined, message: string): void {
    if (!membership) return;
    this.membership.set(membership);
    this.snackBar.open(message, undefined, { duration: 3000 });
  }

  private run(action$: Observable<Membership>, successMessage: string): void {
    action$.subscribe({
      next: (membership) => this.updated(membership, successMessage),
      error: (error) => this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 6000 }),
    });
  }
}
