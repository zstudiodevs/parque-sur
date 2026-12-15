import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ExportButton } from '../../../components/export-button/export-button';
import { MembershipsService } from '../../../services/memberships.service';
import { PlansService } from '../../../services/plans.service';
import { Membership, MembershipSearch, MembershipStatus } from '../../../types/membership.type';
import { Gender, GENDER_OPTIONS } from '../../../types/user.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatIsoDate } from '../../../utils/dates';
import { MEMBERSHIP_STATUS, PLAN_KIND_LABELS } from '../../../utils/membership';
import { provideSpanishPaginator } from '../../../utils/paginator';
import { guidOrNull, isTrue, oneOf } from '../../../utils/query-params';
import { NewMembershipDialog } from '../dialogs/new-membership-dialog';

type View = 'pending' | 'all';

const VIEWS: readonly View[] = ['pending', 'all'];
const MEMBERSHIP_STATUSES = Object.keys(MEMBERSHIP_STATUS) as MembershipStatus[];
const GENDERS = GENDER_OPTIONS.map((option) => option.value);

const PAGE_SIZE = 20;

/** Administración: solicitudes pendientes y listado de afiliaciones con filtro y búsqueda. */
@Component({
  selector: 'app-memberships-list',
  imports: [
    RouterLink,
    ExportButton,
    MatButtonModule,
    MatButtonToggleModule,
    MatCheckboxModule,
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
  private readonly plansService = inject(PlansService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  protected readonly membershipStatus = MEMBERSHIP_STATUS;
  protected readonly planKindLabels = PLAN_KIND_LABELS;
  protected readonly statusOptions = Object.entries(MEMBERSHIP_STATUS) as [
    MembershipStatus,
    { label: string },
  ][];
  protected readonly formatDate = (iso: string) => formatIsoDate(iso.slice(0, 10));
  protected readonly pageSize = PAGE_SIZE;
  protected readonly genderOptions = GENDER_OPTIONS;

  // Query params con el filtro inicial (los enlaces del panel llevan al listado ya filtrado).
  readonly viewParam = input<string>(undefined, { alias: 'view' });
  readonly statusParam = input<string>(undefined, { alias: 'status' });
  readonly pendingMembersParam = input<string>(undefined, { alias: 'pendingMembers' });
  readonly genderParam = input<string>(undefined, { alias: 'gender' });
  readonly planIdParam = input<string>(undefined, { alias: 'planId' });

  protected readonly view = linkedSignal<View>(() => oneOf(this.viewParam(), VIEWS) ?? 'pending');
  protected readonly statusFilter = linkedSignal<MembershipStatus | null>(() =>
    oneOf(this.statusParam(), MEMBERSHIP_STATUSES),
  );
  /** Solo afiliaciones con miembros pendientes de aprobación (en la vista "Todas"). */
  protected readonly pendingMembersFilter = linkedSignal(() => isTrue(this.pendingMembersParam()));
  /** Solo las que tienen algún miembro de ese género (en la vista "Todas"). */
  protected readonly genderFilter = linkedSignal<Gender | null>(() =>
    oneOf(this.genderParam(), GENDERS),
  );
  protected readonly planFilter = linkedSignal<string | null>(() => guidOrNull(this.planIdParam()));
  protected readonly searchText = signal('');
  protected readonly page = signal(1);
  /** La búsqueda espera a que se deje de escribir. */
  private readonly search = toSignal(
    toObservable(this.searchText).pipe(debounceTime(300), distinctUntilChanged()),
    { initialValue: '' },
  );

  /** Los filtros aplicados (sin la página): los usan el listado y la exportación. */
  protected readonly criteria = computed<MembershipSearch>(() =>
    this.view() === 'pending'
      ? { status: 'Pending', pendingMembers: false, search: this.search() }
      : {
          status: this.statusFilter(),
          pendingMembers: this.pendingMembersFilter(),
          search: this.search(),
          gender: this.genderFilter(),
          planId: this.planFilter(),
        },
  );
  /** Descarga la planilla con los filtros aplicados (todas las páginas). */
  protected readonly exportMemberships = () => this.membershipsService.export(this.criteria());
  /** Algún filtro además de la vista: cambia el texto del listado vacío. */
  protected readonly filtered = computed(() => {
    const criteria = this.criteria();
    return this.view() === 'all' && !!(criteria.status || criteria.gender || criteria.planId);
  });

  protected readonly memberships = rxResource({
    params: () => ({ ...this.criteria(), page: this.page(), pageSize: PAGE_SIZE }),
    stream: ({ params }) => this.membershipsService.search(params),
  });
  /** Todos los planes (también los inactivos y bonificados) para el filtro. */
  private readonly plans = rxResource({ stream: () => this.plansService.getPlans(true) });
  protected readonly planOptions = computed(() =>
    this.plans.hasValue()
      ? this.plans.value().map((plan) => ({
          id: plan.id,
          label: plan.isActive ? plan.name : `${plan.name} (inactivo)`,
        }))
      : [],
  );
  /** Contador de la pestaña "Pendientes". */
  private readonly pending = rxResource({
    stream: () => this.membershipsService.search({ status: 'Pending', pageSize: 1 }),
  });
  protected readonly pendingCount = computed(() =>
    this.pending.hasValue() ? this.pending.value().total : null,
  );

  protected readonly result = computed(() =>
    this.memberships.hasValue() ? this.memberships.value() : null,
  );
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

  protected setPendingMembers(value: boolean): void {
    this.pendingMembersFilter.set(value);
    this.page.set(1);
  }

  protected setGender(gender: Gender | null): void {
    this.genderFilter.set(gender);
    this.page.set(1);
  }

  protected setPlan(planId: string | null): void {
    this.planFilter.set(planId);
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
