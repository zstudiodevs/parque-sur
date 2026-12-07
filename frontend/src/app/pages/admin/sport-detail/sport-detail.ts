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
import { confirm } from '../../../components/confirm-dialog/confirm-dialog';
import { CoachesService } from '../../../services/coaches.service';
import { CommitteesService } from '../../../services/committees.service';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { COACH_ROLE_LABELS, CoachAssignment } from '../../../types/coach.type';
import { CommitteeAssignment } from '../../../types/committee.type';
import { SportsService } from '../../../services/sports.service';
import { Category, CATEGORY_GENDER_OPTIONS, Sport, SportFee } from '../../../types/sport.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatIsoDate } from '../../../utils/dates';
import { formatMoney } from '../../../utils/money';
import { describeAgeRange } from '../../../utils/sports';
import { CategoryDialog, CategoryDialogData } from '../dialogs/category-dialog';
import { CoachDialog, CoachDialogData } from '../dialogs/coach-dialog';
import { CommitteeDialog, CommitteeDialogData } from '../dialogs/committee-dialog';
import { FeeDialog, FeeDialogData } from '../dialogs/fee-dialog';
import { SportDialog, SportDialogData } from '../dialogs/sport-dialog';
import { FeeSection } from '../fee-section/fee-section';
import { SportEventsSection } from '../../../components/sport-event/sport-events-section';
import { AuthStore } from '../../../stores/auth.store';

/**
 * Administración de un deporte: nombre, estado, categorías (con sus entrenadores), subcomisión, aranceles y, para el
 * Admin, sus eventos.
 */
@Component({
  selector: 'app-sport-detail',
  imports: [
    RouterLink,
    FeeSection,
    SportEventsSection,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './sport-detail.html',
  styleUrls: ['../../page.scss', './sport-detail.scss'],
})
export class SportDetail {
  private readonly sportsService = inject(SportsService);
  private readonly enrollmentsService = inject(EnrollmentsService);
  private readonly coachesService = inject(CoachesService);
  private readonly committeesService = inject(CommitteesService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  /** Los eventos los gestiona el Admin (no la Secretaría) y la subcomisión. */
  protected readonly isAdmin = inject(AuthStore).isAdmin;
  protected readonly activeCategories = (sport: Sport) =>
    sport.categories.filter((c) => c.isActive).map((c) => ({ id: c.id, name: c.name }));

  /** Parámetro de ruta `:id` (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly formatMoney = formatMoney;
  protected readonly formatIsoDate = formatIsoDate;
  protected readonly describeAgeRange = describeAgeRange;
  protected readonly coachRoleLabels = COACH_ROLE_LABELS;

  protected readonly sport = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.sportsService.getSport(params),
  });
  protected readonly fees = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.sportsService.getFees(params),
  });

  /** Inscriptos por categoría (de Members). */
  private readonly counts = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.enrollmentsService.counts(params),
  });
  protected readonly countsByCategory = computed(
    () =>
      new Map((this.counts.hasValue() ? this.counts.value() : []).map((c) => [c.categoryId, c])),
  );

  /** Entrenadores vigentes y programados del deporte (de Members). */
  protected readonly coaches = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.coachesService.search(params),
  });
  protected readonly coachList = computed(() =>
    this.coaches.hasValue() ? this.coaches.value() : [],
  );

  /** Integrantes vigentes y programados de la subcomisión del deporte (de Members). */
  protected readonly committee = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.committeesService.search(params),
  });
  protected readonly committeeList = computed(() =>
    this.committee.hasValue() ? this.committee.value() : [],
  );
  protected readonly coachesByCategory = computed(() => {
    const byCategory = new Map<string, CoachAssignment[]>();
    for (const coach of this.coachList()) {
      byCategory.set(coach.categoryId, [...(byCategory.get(coach.categoryId) ?? []), coach]);
    }
    return byCategory;
  });

  protected readonly errorMessage = computed(() => {
    const error = this.sport.error();
    return error ? toApiErrorMessage(error) : null;
  });

  /** Categorías agrupadas por género, en el orden de CATEGORY_GENDER_OPTIONS; sin grupos vacíos. */
  protected readonly categoryGroups = computed(() => {
    const categories = this.sport.hasValue() ? this.sport.value().categories : [];
    return CATEGORY_GENDER_OPTIONS.map((option) => ({
      ...option,
      categories: categories.filter((c) => c.gender === option.value),
    })).filter((group) => group.categories.length > 0);
  });

  protected renameSport(sport: Sport): void {
    this.dialog
      .open<SportDialog, SportDialogData, Sport>(SportDialog, { data: { sport } })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) this.sport.set(saved);
      });
  }

  protected toggleSport(sport: Sport): void {
    const activate = !sport.isActive;
    const request = () => this.sportsService.setSportActive(sport.id, activate);
    const confirmed$ = activate
      ? request()
      : confirm(this.dialog, {
          title: `¿Desactivar ${sport.name}?`,
          message:
            'Dejará de ofrecerse para nuevas inscripciones. Sus categorías y aranceles se conservan y puedes reactivarlo cuando quieras.',
          confirmLabel: 'Desactivar',
          danger: true,
        }).pipe(filter(Boolean), switchMap(request));

    this.run(confirmed$, activate ? 'Deporte activado' : 'Deporte desactivado', (saved) =>
      this.sport.set(saved),
    );
  }

  protected openCategory(sport: Sport, category?: Category): void {
    this.dialog
      .open<CategoryDialog, CategoryDialogData, Category>(CategoryDialog, {
        data: { sportId: sport.id, category },
      })
      .afterClosed()
      .subscribe((saved) => {
        if (!saved) return;
        this.sport.reload();
        this.snackBar.open(category ? 'Categoría guardada' : 'Categoría creada', undefined, {
          duration: 3000,
        });
      });
  }

  protected toggleCategory(sport: Sport, category: Category): void {
    const activate = !category.isActive;
    this.run(
      this.sportsService.setCategoryActive(sport.id, category.id, activate),
      activate ? 'Categoría activada' : 'Categoría desactivada',
      () => this.sport.reload(),
    );
  }

  /** Asigna un entrenador; con `categoryId`, a esa categoría (si no, se elige en el diálogo). */
  protected assignCoach(sport: Sport, categoryId?: string): void {
    this.dialog
      .open<CoachDialog, CoachDialogData, CoachAssignment>(CoachDialog, {
        data: {
          categories: sport.categories.filter((c) => c.isActive),
          categoryId,
          save: (request) => this.coachesService.assign(request),
        },
      })
      .afterClosed()
      .subscribe((assignment) => {
        if (!assignment) return;
        this.coaches.reload();
        this.snackBar.open('Entrenador asignado', undefined, { duration: 3000 });
      });
  }

  protected endCoach(coach: CoachAssignment): void {
    const ended$ = confirm(this.dialog, {
      title: `¿Quitar a ${coach.firstName} ${coach.lastName}?`,
      message: coach.isCurrent
        ? `Dejará de entrenar ${coach.categoryName} desde hoy. Queda en el historial.`
        : `Todavía no empezó a entrenar ${coach.categoryName}: la asignación se borra.`,
      confirmLabel: 'Quitar',
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.coachesService.end(coach.id)),
    );
    this.run(ended$, 'Entrenador quitado', () => this.coaches.reload());
  }

  protected assignCommittee(sport: Sport): void {
    this.dialog
      .open<CommitteeDialog, CommitteeDialogData, CommitteeAssignment>(CommitteeDialog, {
        data: {
          sportId: sport.id,
          sportName: sport.name,
          save: (request) => this.committeesService.assign(request),
        },
      })
      .afterClosed()
      .subscribe((assignment) => {
        if (!assignment) return;
        this.committee.reload();
        this.snackBar.open('Integrante agregado a la subcomisión', undefined, { duration: 3000 });
      });
  }

  protected endCommittee(member: CommitteeAssignment): void {
    const ended$ = confirm(this.dialog, {
      title: `¿Quitar a ${member.firstName} ${member.lastName}?`,
      message: member.isCurrent
        ? `Dejará la subcomisión de ${member.sportName} desde hoy. Queda en el historial.`
        : `Todavía no empezó en la subcomisión de ${member.sportName}: la asignación se borra.`,
      confirmLabel: 'Quitar',
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.committeesService.end(member.id)),
    );
    this.run(ended$, 'Integrante quitado de la subcomisión', () => this.committee.reload());
  }

  protected addFee(sport: Sport): void {
    const latest = this.fees.hasValue() ? this.fees.value()[0] : undefined;
    this.dialog
      .open<FeeDialog, FeeDialogData, SportFee>(FeeDialog, {
        data: {
          title: 'Nuevo arancel',
          amountHint: 'Se suma a la cuota social por practicar el deporte',
          latestValidFrom: latest?.validFrom,
          save: (request) => this.sportsService.addFee(sport.id, request),
        },
      })
      .afterClosed()
      .subscribe((fee) => {
        if (!fee) return;
        this.reloadFees();
        this.snackBar.open('Arancel creado', undefined, { duration: 3000 });
      });
  }

  protected removeFee(sport: Sport, fee: SportFee): void {
    const removed$ = confirm(this.dialog, {
      title: '¿Quitar el arancel programado?',
      message: `Se quitará el arancel de ${formatMoney(fee.amount)} que iba a regir desde el ${formatIsoDate(fee.validFrom)}.`,
      confirmLabel: 'Quitar',
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.sportsService.removeFee(sport.id, fee.id)),
    );
    this.run(removed$, 'Arancel quitado', () => this.reloadFees());
  }

  /** Los aranceles cambian también el vigente que muestra el deporte. */
  private reloadFees(): void {
    this.fees.reload();
    this.sport.reload();
  }

  private run<T>(
    action$: Observable<T>,
    successMessage: string,
    onSuccess: (value: T) => void,
  ): void {
    action$.subscribe({
      next: (value) => {
        onSuccess(value);
        this.snackBar.open(successMessage, undefined, { duration: 3000 });
      },
      error: (error) => this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 6000 }),
    });
  }
}
