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
import { MemberList } from '../../../components/membership/member-list';
import { MinorDialog, MinorDialogData } from '../../../components/membership/minor-dialog';
import { MembershipsService } from '../../../services/memberships.service';
import { Member, Membership } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatIsoDate } from '../../../utils/dates';
import {
  ageFrom,
  describePlan,
  formatMemberNumber,
  holderOf,
  MEMBERSHIP_STATUS,
} from '../../../utils/membership';
import { formatMoney } from '../../../utils/money';
import {
  ApproveMembershipDialog,
  ApproveMembershipDialogData,
} from '../dialogs/approve-membership-dialog';
import {
  RejectMembershipDialog,
  RejectMembershipDialogData,
} from '../dialogs/reject-membership-dialog';

/** Administración de una afiliación: revisar la solicitud, cambiar su estado y gestionar sus miembros. */
@Component({
  selector: 'app-membership-detail',
  imports: [
    RouterLink,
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
  protected readonly holder = computed(() => (this.membership.hasValue() ? holderOf(this.membership.value()) : null));
  /** Se pueden sumar miembros a un grupo familiar pendiente o activo (en uno activo entran aprobados). */
  protected readonly canAddMembers = computed(() => {
    const membership = this.membership.hasValue() ? this.membership.value() : null;
    return (
      membership?.plan.kind === 'Family' && (membership.status === 'Pending' || membership.status === 'Active')
    );
  });

  protected approve(membership: Membership): void {
    this.dialog
      .open<ApproveMembershipDialog, ApproveMembershipDialogData, Membership>(ApproveMembershipDialog, {
        data: { membership },
      })
      .afterClosed()
      .subscribe((approved) => this.updated(approved, 'Afiliación aprobada'));
  }

  protected reject(membership: Membership): void {
    this.dialog
      .open<RejectMembershipDialog, RejectMembershipDialogData, Membership>(RejectMembershipDialog, {
        data: { membership },
      })
      .afterClosed()
      .subscribe((rejected) => this.updated(rejected, 'Solicitud rechazada'));
  }

  protected suspend(membership: Membership): void {
    this.confirmThen(
      {
        title: '¿Suspender la afiliación?',
        message: 'Sus miembros siguen en el grupo, pero la afiliación queda en pausa hasta que la reactives.',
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
        message: 'Todos sus miembros dejarán de ser socios con ella. No se puede deshacer: para volver, tendrán que solicitar una nueva.',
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
        data: { save: (email) => this.membershipsService.addMemberWithAccount(membership.id, email) },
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
    this.run(this.membershipsService.approveMember(membership.id, member.id), `${member.firstName} aprobado`);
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

  private confirmThen(data: ConfirmDialogData, action: () => Observable<Membership>, successMessage: string): void {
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
