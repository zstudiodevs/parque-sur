import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { StatCard } from '../../../components/stat-card/stat-card';
import { MembershipsService } from '../../../services/memberships.service';
import { MembershipStats } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';

/** Tarjeta de la sección "Para revisar": cifra de `MembershipStats`, texto y listado filtrado al que lleva. */
interface ReviewItem {
  key: keyof MembershipStats;
  label: string;
  icon: string;
  link: string;
  queryParams?: Record<string, string>;
}

const REVIEW_ITEMS: readonly ReviewItem[] = [
  {
    key: 'pendingMemberships',
    label: 'Afiliaciones pendientes',
    icon: 'how_to_reg',
    link: '/admin/memberships',
  },
  {
    key: 'pendingMembers',
    label: 'Miembros pendientes',
    icon: 'group_add',
    link: '/admin/memberships',
    queryParams: { view: 'all', status: 'Active', pendingMembers: 'true' },
  },
  {
    key: 'pendingEnrollments',
    label: 'Inscripciones pendientes',
    icon: 'sports',
    link: '/admin/enrollments',
  },
];

/** Panel de administración: cifras del club en tarjetas de <app-stat-card>, agrupadas por sección. */
@Component({
  selector: 'app-dashboard',
  imports: [MatIconModule, StatCard],
  templateUrl: './dashboard.html',
  styleUrls: ['../../page.scss', './dashboard.scss'],
})
export class Dashboard {
  private readonly membershipsService = inject(MembershipsService);

  protected readonly reviewItems = REVIEW_ITEMS;

  protected readonly stats = rxResource({ stream: () => this.membershipsService.getStats() });

  protected readonly statsValue = computed(() =>
    this.stats.hasValue() ? this.stats.value() : null,
  );
  protected readonly statsError = computed(() =>
    this.stats.error() ? toApiErrorMessage(this.stats.error()) : null,
  );

  /** Nada pendiente de revisar (solo cuando las cifras ya llegaron). */
  protected readonly allClear = computed(() => {
    const stats = this.statsValue();
    return !!stats && REVIEW_ITEMS.every((item) => stats[item.key] === 0);
  });

  protected readonly activeMembershipsHint = computed(() => {
    const count = this.statsValue()?.activeMemberships;
    if (count === undefined) return undefined;
    return count === 1 ? 'En 1 afiliación activa' : `En ${count} afiliaciones activas`;
  });
}
