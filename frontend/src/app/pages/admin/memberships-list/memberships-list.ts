import { Component, computed, inject, signal } from '@angular/core';
import { rxResource, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { Membership, MembershipStatus } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatIsoDate } from '../../../utils/dates';
import { MEMBERSHIP_STATUS, PLAN_KIND_LABELS } from '../../../utils/membership';
import { provideSpanishPaginator } from '../../../utils/paginator';
import { NewMembershipDialog } from '../dialogs/new-membership-dialog';

type View = 'pending' | 'all';

const PAGE_SIZE = 20;

/** Administración: solicitudes pendientes y listado de afiliaciones con filtro y búsqueda. */
@Component({
  selector: 'app-memberships-list',
  imports: [
    RouterLink,
    MatButtonModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  providers: [provideSpanishPaginator()],
  templateUrl: './memberships-list.html',
  styleUrls: ['../../page.scss', './memberships-list.scss'],
})
export class MembershipsList {
  private readonly membershipsService = inject(MembershipsService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  protected readonly membershipStatus = MEMBERSHIP_STATUS;
  protected readonly planKindLabels = PLAN_KIND_LABELS;
  protected readonly statusOptions = Object.entries(MEMBERSHIP_STATUS) as [MembershipStatus, { label: string }][];
  protected readonly formatDate = (iso: string) => formatIsoDate(iso.slice(0, 10));
  protected readonly pageSize = PAGE_SIZE;

  protected readonly view = signal<View>('pending');
  protected readonly statusFilter = signal<MembershipStatus | null>(null);
  protected readonly searchText = signal('');
  protected readonly page = signal(1);
  /** La búsqueda espera a que se deje de escribir. */
  private readonly search = toSignal(
    toObservable(this.searchText).pipe(debounceTime(300), distinctUntilChanged()),
    { initialValue: '' },
  );

  protected readonly memberships = rxResource({
    params: () => ({
      status: this.view() === 'pending' ? ('Pending' as const) : this.statusFilter(),
      search: this.search(),
      page: this.page(),
      pageSize: PAGE_SIZE,
    }),
    stream: ({ params }) => this.membershipsService.search(params),
  });
  /** Contador de la pestaña "Pendientes". */
  private readonly pending = rxResource({
    stream: () => this.membershipsService.search({ status: 'Pending', pageSize: 1 }),
  });
  protected readonly pendingCount = computed(() => (this.pending.hasValue() ? this.pending.value().total : null));

  protected readonly result = computed(() => (this.memberships.hasValue() ? this.memberships.value() : null));
  protected readonly errorMessage = computed(() => {
    const error = this.memberships.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected setView(view: View): void {
    this.view.set(view);
    this.page.set(1);
  }

  protected setStatus(status: MembershipStatus | null): void {
    this.statusFilter.set(status);
    this.page.set(1);
  }

  protected setSearch(text: string): void {
    this.searchText.set(text);
    this.page.set(1);
  }

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }

  protected createMembership(): void {
    this.dialog
      .open<NewMembershipDialog, undefined, Membership>(NewMembershipDialog)
      .afterClosed()
      .subscribe((membership) => {
        if (membership) void this.router.navigate(['/admin/memberships', membership.id]);
      });
  }
}
