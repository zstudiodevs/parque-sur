import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { ExportButton } from '../../../components/export-button/export-button';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { SportsService } from '../../../services/sports.service';
import { EnrollmentStatus, EnrollmentSummary, Membership } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatIsoDate } from '../../../utils/dates';
import { ENROLLMENT_STATUS, formatMemberNumber } from '../../../utils/membership';
import { provideSpanishPaginator } from '../../../utils/paginator';
import { oneOf } from '../../../utils/query-params';
import { RejectDialog, RejectDialogData } from '../dialogs/reject-dialog';

type View = 'pending' | 'all';

const VIEWS: readonly View[] = ['pending', 'all'];
const ENROLLMENT_STATUSES = Object.keys(ENROLLMENT_STATUS) as EnrollmentStatus[];

const PAGE_SIZE = 20;

/** Administración: inscripciones a deportes pendientes de revisión y listado por deporte y estado. */
@Component({
  selector: 'app-enrollments-list',
  imports: [
    RouterLink,
    ExportButton,
    MatButtonModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTooltipModule,
  ],
  providers: [provideSpanishPaginator()],
  templateUrl: './enrollments-list.html',
  styleUrls: [
    '../../page.scss',
    '../memberships-list/memberships-list.scss',
    './enrollments-list.scss',
  ],
})
export class EnrollmentsList {
  private readonly enrollmentsService = inject(EnrollmentsService);
  private readonly sportsService = inject(SportsService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly enrollmentStatus = ENROLLMENT_STATUS;
  protected readonly statusOptions = Object.entries(ENROLLMENT_STATUS) as [
    EnrollmentStatus,
    { label: string },
  ][];
  protected readonly formatMemberNumber = formatMemberNumber;
  protected readonly formatDate = (iso: string) => formatIsoDate(iso.slice(0, 10));
  protected readonly pageSize = PAGE_SIZE;

  // Query params con el filtro inicial (los enlaces del panel llevan al listado ya filtrado).
  readonly viewParam = input<string>(undefined, { alias: 'view' });
  readonly statusParam = input<string>(undefined, { alias: 'status' });
  readonly sportIdParam = input<string>(undefined, { alias: 'sportId' });

  protected readonly view = linkedSignal<View>(() => oneOf(this.viewParam(), VIEWS) ?? 'pending');
  protected readonly sportFilter = linkedSignal<string | null>(() => this.sportIdParam() || null);
  protected readonly statusFilter = linkedSignal<EnrollmentStatus | null>(() =>
    oneOf(this.statusParam(), ENROLLMENT_STATUSES),
  );
  protected readonly page = signal(1);

  protected readonly sports = rxResource({ stream: () => this.sportsService.getSports(true) });
  /** Los filtros aplicados (sin la página): los usan el listado y la exportación. */
  private readonly criteria = computed(() => ({
    status: this.view() === 'pending' ? ('Pending' as const) : this.statusFilter(),
    sportId: this.sportFilter(),
  }));
  protected readonly enrollments = rxResource({
    params: () => ({ ...this.criteria(), page: this.page(), pageSize: PAGE_SIZE }),
    stream: ({ params }) => this.enrollmentsService.search(params),
  });
  /** Descarga la planilla con los filtros aplicados (todas las páginas). */
  protected readonly exportEnrollments = () => this.enrollmentsService.export(this.criteria());
  /** Contador de la pestaña "Pendientes" (de todos los deportes). */
  private readonly pending = rxResource({
    stream: () => this.enrollmentsService.search({ status: 'Pending', pageSize: 1 }),
  });
  protected readonly pendingCount = computed(() =>
    this.pending.hasValue() ? this.pending.value().total : null,
  );

  protected readonly result = computed(() =>
    this.enrollments.hasValue() ? this.enrollments.value() : null,
  );
  protected readonly errorMessage = computed(() => {
    const error = this.enrollments.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected setView(view: View): void {
    this.view.set(view);
    this.page.set(1);
  }

  protected setSport(sportId: string | null): void {
    this.sportFilter.set(sportId);
    this.page.set(1);
  }

  protected setStatus(status: EnrollmentStatus | null): void {
    this.statusFilter.set(status);
    this.page.set(1);
  }

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }

  protected approve(item: EnrollmentSummary): void {
    this.enrollmentsService.approve(item.membershipId, item.id).subscribe({
      next: () => this.done(`${item.memberName} inscripto en ${item.sportName}`),
      error: (error) => this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 6000 }),
    });
  }

  protected reject(item: EnrollmentSummary): void {
    this.dialog
      .open<RejectDialog<Membership>, RejectDialogData<Membership>, Membership>(RejectDialog, {
        data: {
          title: `Rechazar ${item.sportName} de ${item.memberName}`,
          hint: 'El socio verá el motivo junto a la inscripción.',
          save: (reason) => this.enrollmentsService.reject(item.membershipId, item.id, reason),
        },
      })
      .afterClosed()
      .subscribe((updated) => {
        if (updated) this.done('Inscripción rechazada');
      });
  }

  private done(message: string): void {
    this.enrollments.reload();
    this.pending.reload();
    this.snackBar.open(message, undefined, { duration: 3000 });
  }
}
