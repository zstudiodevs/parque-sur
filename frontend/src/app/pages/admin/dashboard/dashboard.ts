import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { BarItem, BarList } from '../../../components/bar-list/bar-list';
import { BillingStats } from '../../../components/billing/billing-stats';
import { ColumnChart, ColumnItem } from '../../../components/column-chart/column-chart';
import { formatStat, StatCard, StatDelta } from '../../../components/stat-card/stat-card';
import { DashboardAlerts } from './dashboard-alerts';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { MembershipsService } from '../../../services/memberships.service';
import {
  CompositionStats,
  CountByKey,
  MembershipStats,
  MonthTrend,
  RevenueLine,
  SportEnrollmentStats,
} from '../../../types/membership.type';
import { CATEGORY_GENDER_OPTIONS } from '../../../types/sport.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { PLAN_KIND_LABELS } from '../../../utils/membership';
import { formatMoney } from '../../../utils/money';

/** Tarjeta de la sección "Para revisar": cifra de `MembershipStats`, texto y listado filtrado al que lleva. */
interface ReviewItem {
  key: keyof MembershipStats;
  label: string;
  icon: string;
  link: string;
  queryParams?: Record<string, string>;
}

/** Meses que muestra la sección "Evolución" (el actual incluido). */
const TREND_MONTHS = 6;

const GENDER_LABELS: Record<string, string> = { Female: 'Femenino', Male: 'Masculino' };

const AGE_RANGE_LABELS: Record<string, string> = {
  '0-10': 'Hasta 10 años',
  '11-14': '11 a 14 años',
  '15-17': '15 a 17 años',
  '18-29': '18 a 29 años',
  '30-49': '30 a 49 años',
  '50+': '50 años o más',
};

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
  imports: [
    BarList,
    BillingStats,
    ColumnChart,
    DashboardAlerts,
    MatButtonModule,
    MatIconModule,
    RouterLink,
    StatCard,
  ],
  templateUrl: './dashboard.html',
  styleUrls: ['../../page.scss', './dashboard.scss'],
})
export class Dashboard {
  private readonly membershipsService = inject(MembershipsService);
  private readonly enrollmentsService = inject(EnrollmentsService);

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

  protected readonly alerts = rxResource({ stream: () => this.membershipsService.getAlerts() });
  protected readonly alertsValue = computed(() =>
    this.alerts.hasValue() ? this.alerts.value() : null,
  );
  protected readonly alertsError = computed(() =>
    this.alerts.error() ? toApiErrorMessage(this.alerts.error()) : null,
  );
  /** La sección de avisos solo aparece si hay alguno (o si no se pudieron cargar). */
  protected readonly showAlerts = computed(() => {
    const alerts = this.alertsValue();
    return (
      !!this.alertsError() ||
      (!!alerts && alerts.turningFifteenTotal + alerts.categoryMismatchTotal > 0)
    );
  });

  protected readonly trends = rxResource({
    stream: () => this.membershipsService.getTrends(TREND_MONTHS),
  });
  protected readonly trendsValue = computed(() =>
    this.trends.hasValue() ? this.trends.value() : null,
  );
  protected readonly trendsError = computed(() =>
    this.trends.error() ? toApiErrorMessage(this.trends.error()) : null,
  );
  /** Mes en curso y el anterior, para comparar. */
  protected readonly currentMonth = computed(() => this.trendsValue()?.months.at(-1) ?? null);
  private readonly previousMonth = computed(() => this.trendsValue()?.months.at(-2) ?? null);
  protected readonly newMembersDelta = computed(() => this.monthDelta((m) => m.newMembers, 'up'));
  protected readonly leftMembersDelta = computed(() =>
    this.monthDelta((m) => m.leftMembers, 'down'),
  );
  protected readonly newMembersHint = computed(() => {
    const month = this.currentMonth();
    if (!month) return undefined;
    return `${month.newMemberships} ${month.newMemberships === 1 ? 'afiliación' : 'afiliaciones'} y ${month.newEnrollments} ${month.newEnrollments === 1 ? 'inscripción' : 'inscripciones'} aprobadas`;
  });
  protected readonly approvalHint = computed(() => {
    const trends = this.trendsValue();
    if (!trends) return undefined;
    const enrollments = trends.averageEnrollmentApprovalHours;
    const detail =
      enrollments === null
        ? 'sin inscripciones'
        : `inscripciones: ${formatStat(enrollments, 'hours')}`;
    return `De afiliaciones; ${detail} · últimos ${trends.approvalWindowDays} días`;
  });
  protected readonly newMembersColumns = computed(() =>
    toMonthColumns(this.trendsValue()?.months ?? [], (m) => m.newMembers, ['alta', 'altas']),
  );
  protected readonly leftMembersColumns = computed(() =>
    toMonthColumns(this.trendsValue()?.months ?? [], (m) => m.leftMembers, ['baja', 'bajas']),
  );

  protected readonly composition = rxResource({
    stream: () => this.membershipsService.getComposition(),
  });
  protected readonly compositionValue = computed(() =>
    this.composition.hasValue() ? this.composition.value() : null,
  );
  protected readonly compositionError = computed(() =>
    this.composition.error() ? toApiErrorMessage(this.composition.error()) : null,
  );
  protected readonly membersByPlan = computed(() => toPlanBars(this.compositionValue()));
  protected readonly membersByGender = computed(() =>
    toShareBars(this.compositionValue()?.byGender ?? [], GENDER_LABELS),
  );
  protected readonly membersByAge = computed(() =>
    toShareBars(this.compositionValue()?.byAgeRange ?? [], AGE_RANGE_LABELS),
  );

  protected readonly revenue = rxResource({ stream: () => this.membershipsService.getRevenue() });
  protected readonly revenueValue = computed(() =>
    this.revenue.hasValue() ? this.revenue.value() : null,
  );
  protected readonly revenueError = computed(() =>
    this.revenue.error() ? toApiErrorMessage(this.revenue.error()) : null,
  );
  protected readonly revenueHint = computed(() => {
    const revenue = this.revenueValue();
    if (!revenue) return undefined;
    return `Cuota social ${formatMoney(revenue.planFees)} · Aranceles ${formatMoney(revenue.sportFees)}`;
  });
  protected readonly revenueByPlan = computed(() =>
    toBarItems(this.revenueValue()?.byPlan ?? [], '/admin/plans', ['afiliación', 'afiliaciones']),
  );
  protected readonly revenueBySport = computed(() =>
    toBarItems(this.revenueValue()?.bySport ?? [], '/admin/sports', [
      'inscripción',
      'inscripciones',
    ]),
  );

  protected readonly sportStats = rxResource({ stream: () => this.enrollmentsService.getStats() });
  protected readonly sportStatsValue = computed(() =>
    this.sportStats.hasValue() ? this.sportStats.value() : null,
  );
  protected readonly sportStatsError = computed(() =>
    this.sportStats.error() ? toApiErrorMessage(this.sportStats.error()) : null,
  );
  protected readonly activeEnrollments = computed(() => {
    const sports = this.sportStatsValue();
    return sports ? sports.reduce((sum, sport) => sum + sport.activeCount, 0) : null;
  });
  protected readonly enrolledBySport = computed(() => toSportBars(this.sportStatsValue() ?? []));
  /** Categorías activas de deportes activos sin ningún inscripto (ni pendiente). */
  protected readonly emptyCategories = computed(() =>
    findEmptyCategories(this.sportStatsValue() ?? []),
  );
  protected readonly emptyCategoriesHint = computed(() => {
    const sports = this.sportStatsValue();
    if (!sports) return undefined;
    const total = sports.flatMap((s) => s.categories).filter((c) => c.isActive).length;
    return total === 1 ? 'De 1 categoría activa' : `De ${total} categorías activas`;
  });

  private monthDelta(
    pick: (month: MonthTrend) => number,
    goodWhen: StatDelta['goodWhen'],
  ): StatDelta | null {
    const current = this.currentMonth();
    const previous = this.previousMonth();
    if (!current || !previous) return null;
    return {
      value: pick(current) - pick(previous),
      label: `vs ${monthName(previous.month, 'long')}`,
      goodWhen,
    };
  }

  protected readonly activeMembershipsHint = computed(() => {
    const count = this.statsValue()?.activeMemberships;
    if (count === undefined) return undefined;
    return count === 1 ? 'En 1 afiliación activa' : `En ${count} afiliaciones activas`;
  });
}

/**
 * Líneas de ingreso como barras: subtotal en pesos y el detalle "3 afiliaciones × $ 15.000", con las que no pagan
 * ("· 1 bonificada": plan bonificado o inscripciones bonificadas).
 */
function toBarItems(
  lines: RevenueLine[],
  basePath: string,
  [one, many]: [string, string],
): BarItem[] {
  return lines.map((line) => ({
    id: line.id,
    label: line.name,
    value: line.subtotal,
    valueLabel: formatMoney(line.subtotal),
    detail:
      (line.unitFee === null
        ? `${line.count} ${line.count === 1 ? one : many} · sin cuota vigente`
        : `${line.count} ${line.count === 1 ? one : many} × ${formatMoney(line.unitFee)}`) +
      (line.bonified > 0
        ? ` · ${line.bonified} ${line.bonified === 1 ? 'bonificada' : 'bonificadas'}`
        : ''),
    link: [basePath, line.id],
  }));
}

/** Inscriptos activos por deporte, con los pendientes como detalle. */
function toSportBars(sports: SportEnrollmentStats[]): BarItem[] {
  return sports.map((sport) => ({
    id: sport.sportId,
    label: sport.isActive ? sport.sportName : `${sport.sportName} (inactivo)`,
    value: sport.activeCount,
    detail:
      sport.pendingCount === 0
        ? undefined
        : `${sport.pendingCount} ${sport.pendingCount === 1 ? 'pendiente' : 'pendientes'} de aprobar`,
    link: ['/admin/sports', sport.sportId],
  }));
}

export interface EmptyCategory {
  id: string;
  sportId: string;
  sportName: string;
  name: string;
  genderLabel: string;
}

function findEmptyCategories(sports: SportEnrollmentStats[]): EmptyCategory[] {
  return sports.flatMap((sport) =>
    sport.categories
      .filter((c) => c.isActive && c.activeCount + c.pendingCount === 0)
      .map((c) => ({
        id: c.categoryId,
        sportId: sport.sportId,
        sportName: sport.sportName,
        name: c.name,
        genderLabel: CATEGORY_GENDER_OPTIONS.find((o) => o.value === c.gender)?.label ?? '',
      })),
  );
}

/** Socios activos por plan, con sus afiliaciones y el tipo de plan como detalle. */
function toPlanBars(composition: CompositionStats | null): BarItem[] {
  return (composition?.byPlan ?? []).map((plan) => ({
    id: plan.planId,
    label: plan.name,
    value: plan.members,
    detail: `${plan.memberships} ${plan.memberships === 1 ? 'afiliación' : 'afiliaciones'} · ${PLAN_KIND_LABELS[plan.kind]}`,
    link: ['/admin/plans', plan.planId],
  }));
}

/** Reparto de los socios (género, edad) en el orden recibido: cantidad y porcentaje del total. */
function toShareBars(counts: CountByKey[], labels: Record<string, string>): BarItem[] {
  const total = counts.reduce((sum, c) => sum + c.count, 0);
  return counts.map((c) => ({
    id: c.key,
    label: labels[c.key] ?? 'Sin dato',
    value: c.count,
    valueLabel: total === 0 ? '0' : `${c.count} · ${Math.round((c.count / total) * 100)} %`,
  }));
}

/** Nombre del mes de una clave yyyy-MM ("septiembre" o "sept"). */
function monthName(month: string, style: 'long' | 'short'): string {
  const [year, monthNumber] = month.split('-').map(Number);
  return new Date(year, monthNumber - 1, 1)
    .toLocaleDateString('es-AR', { month: style })
    .replace('.', '');
}

/** Una columna por mes, con el mes corto como etiqueta y el completo en el tooltip. */
function toMonthColumns(
  months: MonthTrend[],
  pick: (month: MonthTrend) => number,
  [one, many]: [string, string],
): ColumnItem[] {
  return months.map((month) => {
    const value = pick(month);
    return {
      id: month.month,
      label: monthName(month.month, 'short'),
      value,
      title: `${monthName(month.month, 'long')} ${month.month.slice(0, 4)}: ${value} ${value === 1 ? one : many}`,
    };
  });
}
