import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { BarItem, BarList } from '../../components/bar-list/bar-list';
import { StatCard } from '../../components/stat-card/stat-card';
import { CoachesService } from '../../services/coaches.service';
import { COACH_ROLE_LABELS, CoachSport } from '../../types/coach.type';
import { CATEGORY_GENDER_OPTIONS } from '../../types/sport.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { describeAgeRange } from '../../utils/sports';

/**
 * Panel del entrenador: sus categorías vigentes por deporte, con los inscriptos activos de cada una (y los que esperan
 * aprobación). Si no entrena ninguna categoría, lo explica.
 */
@Component({
  selector: 'app-coach-dashboard',
  imports: [BarList, MatIconModule, MatProgressSpinnerModule, StatCard],
  templateUrl: './coach-dashboard.html',
  styleUrls: ['../page.scss', './coach-dashboard.scss'],
})
export class CoachDashboard {
  private readonly coachesService = inject(CoachesService);

  protected readonly dashboard = rxResource({ stream: () => this.coachesService.getMine() });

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

  protected readonly categoriesHint = computed(() => {
    const count = this.sports()?.length ?? 0;
    return count === 1 ? 'En 1 deporte' : `En ${count} deportes`;
  });

  /** Cada deporte con una barra por categoría. */
  protected readonly sections = computed(() =>
    (this.sports() ?? []).map((sport) => ({ sport, bars: toBars(sport) })),
  );
}

/** Una barra por categoría: inscriptos activos, con edades, rol y pendientes como detalle. */
function toBars(sport: CoachSport): BarItem[] {
  return sport.categories.map((category) => {
    const gender = CATEGORY_GENDER_OPTIONS.find((o) => o.value === category.gender)?.label;
    const details = [
      describeAgeRange(category.minAge, category.maxAge),
      COACH_ROLE_LABELS[category.role],
    ];
    if (category.pendingCount > 0) {
      details.push(
        `${category.pendingCount} ${category.pendingCount === 1 ? 'pendiente' : 'pendientes'} de aprobar`,
      );
    }
    if (!category.isActive) details.push('inactiva');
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
