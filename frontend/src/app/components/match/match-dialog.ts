import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  form,
  FormField,
  FormSubmitOptions,
  maxLength,
  minLength,
  required,
  submit,
  validate,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom, map, Observable } from 'rxjs';
import { Match, MatchDetailsRequest } from '../../types/match.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { provideSpanishDates, startOfToday } from '../../utils/dates';
import { DateMask } from '../../utils/date-mask';
import { splitLocal, toUtcIso } from '../../utils/match';
import { freeTextRule, labelRule } from '../../utils/safe-text';
import { MATCH_LIMITS } from '../../utils/validation';

/** Un jugador que se puede citar (de la categoría, con inscripción activa). */
export interface CallablePlayer {
  memberId: string;
  name: string;
}

export interface MatchDialogData {
  /** Partido a editar; sin él, es un alta. */
  match?: Match;
  /** Solo en el alta: jugadores entre los que elegir a los citados (todos marcados de entrada). */
  players?: CallablePlayer[];
  /** Guarda los datos (y, en el alta, los citados). */
  save: (details: MatchDetailsRequest, calledMemberIds: string[]) => Observable<Match>;
}

interface MatchModel {
  day: Date | null;
  time: string;
  meetTime: string;
  opponent: string;
  isHome: boolean;
  location: string;
  notes: string;
}

const TIME = /^([01]\d|2[0-3]):[0-5]\d$/;

/** Alta o edición de un partido (fecha, hora, rival, local o visitante, lugar e indicaciones). Se cierra con el partido. */
@Component({
  selector: 'app-match-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatButtonToggleModule,
    MatCheckboxModule,
    DateMask,
    MatDatepickerModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  providers: [provideSpanishDates()],
  template: `
    <h2 mat-dialog-title>{{ data.match ? 'Editar partido' : 'Nuevo partido' }}</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }

        <mat-form-field appearance="outline">
          <mat-label>Rival</mat-label>
          <input matInput autocomplete="off" [formField]="matchForm.opponent" />
          <mat-error>{{ matchForm.opponent().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <mat-button-toggle-group
          class="venue"
          hideSingleSelectionIndicator
          aria-label="Local o visitante"
          [value]="model().isHome"
          (change)="setHome($event.value)"
        >
          <mat-button-toggle [value]="true">Local</mat-button-toggle>
          <mat-button-toggle [value]="false">Visitante</mat-button-toggle>
        </mat-button-toggle-group>

        <div class="row">
          <mat-form-field appearance="outline">
            <mat-label>Día</mat-label>
            <input
              matInput
              inputmode="numeric"
              placeholder="dd/mm/aaaa"
              [min]="today"
              appDateMask
              [matDatepicker]="dayPicker"
              [formField]="matchForm.day"
            />
            <mat-datepicker-toggle matIconSuffix [for]="dayPicker" />
            <mat-datepicker #dayPicker [touchUi]="isHandset()" />
            <mat-error>{{ dayError() }}</mat-error>
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Hora</mat-label>
            <input matInput type="time" [formField]="matchForm.time" />
            <mat-error>{{ matchForm.time().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        </div>

        <mat-form-field appearance="outline">
          <mat-label>Presentación (opcional)</mat-label>
          <input matInput type="time" [formField]="matchForm.meetTime" />
          <mat-hint>A qué hora tienen que estar los jugadores</mat-hint>
          <mat-error>{{ matchForm.meetTime().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Lugar (opcional)</mat-label>
          <input matInput autocomplete="off" [formField]="matchForm.location" />
          <mat-error>{{ matchForm.location().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Indicaciones (opcional)</mat-label>
          <textarea matInput rows="3" [formField]="matchForm.notes"></textarea>
          <mat-hint>Indumentaria, traslado, lo que tengan que saber</mat-hint>
          <mat-error>{{ matchForm.notes().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        @if (data.players; as players) {
          <fieldset class="players">
            <legend class="group-label">
              Citados ({{ called().size }} de {{ players.length }})
              <button mat-button type="button" (click)="toggleAll()">
                {{ called().size === players.length ? 'Ninguno' : 'Todos' }}
              </button>
            </legend>
            @if (players.length === 0) {
              <p class="muted">La categoría todavía no tiene jugadores con inscripción activa.</p>
            }
            @for (p of players; track p.memberId) {
              <mat-checkbox [checked]="called().has(p.memberId)" (change)="toggle(p.memberId)">
                {{ p.name }}
              </mat-checkbox>
            }
          </fieldset>
        }
      </mat-dialog-content>

      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          {{ data.match ? 'Guardar' : 'Crear partido' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrls: ['../dialog-form.scss', './match-dialog.scss'],
})
export class MatchDialog {
  protected readonly data = inject<MatchDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<MatchDialog, Match>>(MatDialogRef);

  protected readonly today = startOfToday();
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<MatchModel>(initialModel(this.data.match));
  protected readonly called = signal(new Set((this.data.players ?? []).map((p) => p.memberId)));

  protected readonly matchForm = form(this.model, (path) => {
    required(path.opponent, { message: 'Escribe el rival' });
    minLength(path.opponent, MATCH_LIMITS.opponentMin, {
      message: `Al menos ${MATCH_LIMITS.opponentMin} caracteres`,
    });
    maxLength(path.opponent, MATCH_LIMITS.opponentMax, {
      message: `Como máximo ${MATCH_LIMITS.opponentMax} caracteres`,
    });
    labelRule(path.opponent);
    required(path.day, { message: 'Elige el día' });
    required(path.time, { message: 'Indica la hora' });
    validate(path.time, ({ value }) =>
      value() && !TIME.test(value()) ? { kind: 'time', message: 'Hora no válida' } : null,
    );
    validate(path.meetTime, ({ value, valueOf }) => {
      if (!value()) return null;
      if (!TIME.test(value())) return { kind: 'time', message: 'Hora no válida' };
      const time = valueOf(path.time);
      return TIME.test(time) && value() > time
        ? { kind: 'meetAfterStart', message: 'Tiene que ser antes del partido' }
        : null;
    });
    maxLength(path.location, MATCH_LIMITS.locationMax, {
      message: `Como máximo ${MATCH_LIMITS.locationMax} caracteres`,
    });
    freeTextRule(path.location);
    maxLength(path.notes, MATCH_LIMITS.notesMax, {
      message: `Como máximo ${MATCH_LIMITS.notesMax} caracteres`,
    });
    freeTextRule(path.notes);
  });

  protected readonly submitting = computed(() => this.matchForm().submitting());
  protected readonly dayError = computed(() => {
    const error = this.matchForm.day().errors()[0];
    if (!error) return '';
    return error.message ?? DAY_ERRORS[error.kind] ?? 'Fecha no válida';
  });

  protected setHome(isHome: boolean): void {
    this.model.update((m) => ({ ...m, isHome }));
  }

  protected toggle(memberId: string): void {
    this.called.update((set) => {
      const next = new Set(set);
      if (!next.delete(memberId)) next.add(memberId);
      return next;
    });
  }

  protected toggleAll(): void {
    const players = this.data.players ?? [];
    this.called.set(
      this.called().size === players.length ? new Set() : new Set(players.map((p) => p.memberId)),
    );
  }

  private readonly submission: FormSubmitOptions<unknown, MatchModel> = {
    action: async () => {
      this.error.set(null);
      const { day, time, meetTime, opponent, isHome, location, notes } = this.model();
      const details: MatchDetailsRequest = {
        startsAt: toUtcIso(day!, time),
        meetAt: meetTime ? toUtcIso(day!, meetTime) : null,
        opponent: opponent.trim(),
        isHome,
        location: location.trim() || null,
        notes: notes.trim() || null,
      };
      try {
        const match = await firstValueFrom(this.data.save(details, [...this.called()]));
        this.dialogRef.close(match);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
    onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.matchForm, this.submission);
  }
}

const DAY_ERRORS: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
  matDatepickerMin: 'El partido no puede ser en el pasado',
};

function initialModel(match: Match | undefined): MatchModel {
  if (!match) {
    return {
      day: null,
      time: '',
      meetTime: '',
      opponent: '',
      isHome: true,
      location: '',
      notes: '',
    };
  }
  const start = splitLocal(match.startsAt);
  return {
    day: start.day,
    time: start.time,
    meetTime: match.meetAt ? splitLocal(match.meetAt).time : '',
    opponent: match.opponent,
    isHome: match.isHome,
    location: match.location ?? '',
    notes: match.notes ?? '',
  };
}
