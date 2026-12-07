import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { BarItem, BarList } from '../../components/bar-list/bar-list';
import { SportEventsSection } from '../../components/sport-event/sport-events-section';
import { StatCard } from '../../components/stat-card/stat-card';
import { CommitteesService } from '../../services/committees.service';
import { CommitteeSport } from '../../types/committee.type';
import { CATEGORY_GENDER_OPTIONS } from '../../types/sport.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { describeAgeRange } from '../../utils/sports';

/**
 * Panel de la subcomisión: los deportes cuya subcomisión integra el usuario, con los inscriptos de cada categoría.
 * Cada categoría lleva a su plantel, donde se gestionan partidos y entrenamientos (el mismo del entrenador); debajo,
 * los eventos de cada deporte, con "Nuevo evento".
 */
@Component({
  selector: 'app-committee-dashboard',
  imports: [BarList, MatIconModule, MatProgressSpinnerModule, SportEventsSection, StatCard],
  templateUrl: './committee-dashboard.html',
  styleUrls: ['../page.scss', '../coach/coach-dashboard.scss', './committee-dashboard.scss'],
})
export class CommitteeDashboard {
  private readonly committeesService = inject(CommitteesService);

  protected readonly dashboard = rxResource({ stream: () => this.committeesService.getMine() });

  protected readonly sports = computed(() =>
    this.dashboard.hasValue() ? this.dashboard.value().sports : null,
  );
  protected readonly errorMessage = computed(() =>
    this.dashboard.error() ? toApiErrorMessage(this.dashboard.error()) : null,
  );

  protected readonly totals = computed(() => {
    const sports = this.sports() ?? [];
    return {
      active: sports.reduce((sum, sport) => sum + sport.activeCount, 0),
      pending: sports.reduce((sum, sport) => sum + sport.pendingCount, 0),
      categories: sports.reduce((sum, sport) => sum + sport.categories.length, 0),
    };
  });

  /** Cada deporte con una barra por categoría. */
  protected readonly sections = computed(() =>
    (this.sports() ?? []).map((sport) => ({
      sport,
      bars: toBars(sport),
      categories: sport.categories.map((c) => ({ id: c.categoryId, name: c.name })),
    })),
  );
}

/** Una barra por categoría: inscriptos activos, con edades y pendientes como detalle. */
function toBars(sport: CommitteeSport): BarItem[] {
  return sport.categories.map((category) => {
    const gender = CATEGORY_GENDER_OPTIONS.find((o) => o.value === category.gender)?.label;
    const details = [describeAgeRange(category.minAge, category.maxAge)];
    if (category.pendingCount > 0) {
      details.push(
        `${category.pendingCount} ${category.pendingCount === 1 ? 'pendiente' : 'pendientes'} de aprobar`,
      );
    }
    return {
      id: category.categoryId,
      label: gender ? `${category.name} · ${gender}` : category.name,
      value: category.activeCount,
      valueLabel: `${category.activeCount} ${category.activeCount === 1 ? 'inscripto' : 'inscriptos'}`,
      detail: details.join(' · '),
      link: ['/coach/categories', category.categoryId],
    };
  });
}
