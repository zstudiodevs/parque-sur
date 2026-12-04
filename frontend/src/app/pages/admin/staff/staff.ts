import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { filter, switchMap } from 'rxjs';
import { confirm } from '../../../components/confirm-dialog/confirm-dialog';
import { StaffService } from '../../../services/staff.service';
import { AuthStore } from '../../../stores/auth.store';
import { Role, ROLES } from '../../../types/auth.type';
import { ROLE_INFO, StaffMember } from '../../../types/staff.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { StaffDialog, StaffDialogData } from '../dialogs/staff-dialog';

/**
 * Administración (solo Admin): quién tiene los roles de administración y qué puede hacer cada uno. El cambio se
 * aplica cuando la persona renueva su sesión (en unos minutos, o al volver a entrar).
 */
@Component({
  selector: 'app-staff',
  imports: [MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './staff.html',
  styleUrls: ['../../page.scss', './staff.scss'],
})
export class Staff {
  private readonly staffService = inject(StaffService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly store = inject(AuthStore);

  protected readonly roleInfo = ROLE_INFO;
  protected readonly roleLegend = [ROLES.admin, ROLES.secretary].map((role) => ROLE_INFO[role]);

  protected readonly staff = rxResource({ stream: () => this.staffService.getStaff() });
  protected readonly list = computed(() => (this.staff.hasValue() ? this.staff.value() : []));
  protected readonly errorMessage = computed(() => {
    const error = this.staff.error();
    return error ? toApiErrorMessage(error) : null;
  });

  /** Un Admin no puede quitarse su propio rol Admin (la API tampoco lo permite). */
  protected canRemove(member: StaffMember, role: Role): boolean {
    return !(role === ROLES.admin && member.userId === this.store.user()?.id);
  }

  protected add(): void {
    this.dialog
      .open<StaffDialog, StaffDialogData, StaffMember>(StaffDialog, {
        data: { save: (request) => this.staffService.assign(request) },
      })
      .afterClosed()
      .subscribe((member) => {
        if (!member) return;
        this.staff.reload();
        this.snackBar.open(
          `${member.firstName} ${member.lastName} ya es parte del personal. Lo verá al volver a entrar.`,
          undefined,
          { duration: 5000 },
        );
      });
  }

  protected remove(member: StaffMember, role: Role): void {
    const name = `${member.firstName} ${member.lastName}`;
    confirm(this.dialog, {
      title: `¿Quitar el rol ${ROLE_INFO[role].label} a ${name}?`,
      message: 'Deja de tener esos permisos en cuanto renueve su sesión (unos minutos).',
      confirmLabel: 'Quitar',
      danger: true,
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.staffService.remove(member.userId, role)),
      )
      .subscribe({
        next: () => {
          this.staff.reload();
          this.snackBar.open('Rol quitado', undefined, { duration: 3000 });
        },
        error: (error) =>
          this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 6000 }),
      });
  }
}
