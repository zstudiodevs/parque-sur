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
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom, map, Observable } from 'rxjs';
import { SportEvent, SportEventDetailsRequest } from '../../types/sport-event.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { DateMask } from '../../utils/date-mask';
import { provideSpanishDates, startOfToday } from '../../utils/dates';
import { splitLocal, toUtcIso } from '../../utils/match';
import { freeTextRule, labelRule } from '../../utils/safe-text';
import { SPORT_EVENT_LIMITS } from '../../utils/validation';

export interface SportEventDialogData {
  /** Evento a editar; sin él, es un alta. */
  event?: SportEvent;
  /** Categorías activas del deporte, para elegir a quién va dirigido. */
  categories: { id: string; name: string }[];
  save: (details: SportEventDetailsRequest) => Observable<SportEvent>;
}

interface SportEventModel {
  title: string;
  day: Date | null;
  time: string;
  endDay: Date | null;
  endTime: string;
  location: string;
  description: string;
}

const TIME = /^([01]\d|2[0-3]):[0-5]\d$/;

/**
 * Alta o edición de un evento del deporte: nombre, día y hora, fin opcional (otro día, para un viaje o un torneo de
 * varios días), lugar, descripción y a quién va dirigido (todo el deporte o algunas categorías). Se cierra con el evento.
 */
@Component({
  selector: 'app-sport-event-dialog',
  imports: [
    DateMask,
    FormField,
    MatButtonModule,
    MatCheckboxModule,
    MatDatepickerModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  providers: [provideSpanishDates()],
  template: `
    <h2 mat-dialog-title>{{ data.event ? 'Editar evento' : 'Nuevo evento' }}</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }

        <mat-form-field appearance="outline">
          <mat-label>Nombre</mat-label>
          <input matInput autocomplete="off" [formField]="eventForm.title" />
          <mat-hint>Torneo, encuentro, cena de fin de año, viaje…</mat-hint>
          <mat-error>{{ eventForm.title().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <div class="row">
          <mat-form-field appearance="outline">
            <mat-label>Día</mat-label>
            <input
              matInput
              inputmode="numeric"
              placeholder="dd/mm/aaaa"
              [min]="today"
              [matDatepicker]="dayPicker"
              appDateMask
              [formField]="eventForm.day"
            />
            <mat-datepicker-toggle matIconSuffix [for]="dayPicker" />
            <mat-datepicker #dayPicker [touchUi]="isHandset()" />
            <mat-error>{{ dayError(eventForm.day().errors()[0]) }}</mat-error>
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Hora</mat-label>
            <input matInput type="time" [formField]="eventForm.time" />
            <mat-error>{{ eventForm.time().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        </div>

        <div class="row">
          <mat-form-field appearance="outline">
            <mat-label>Termina el día (opcional)</mat-label>
            <input
              matInput
              inputmode="numeric"
              placeholder="dd/mm/aaaa"
              [min]="today"
              [matDatepicker]="endPicker"
              appDateMask
              [formField]="eventForm.endDay"
            />
            <mat-datepicker-toggle matIconSuffix [for]="endPicker" />
            <mat-datepicker #endPicker [touchUi]="isHandset()" />
            <mat-hint>Si dura más de un día</mat-hint>
            <mat-error>{{ dayError(eventForm.endDay().errors()[0]) }}</mat-error>
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Hasta (opcional)</mat-label>
            <input matInput type="time" [formField]="eventForm.endTime" />
            <mat-error>{{ eventForm.endTime().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        </div>

        <mat-form-field appearance="outline">
          <mat-label>Lugar (opcional)</mat-label>
          <input matInput autocomplete="off" [formField]="eventForm.location" />
          <mat-error>{{ eventForm.location().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Descripción (opcional)</mat-label>
          <textarea matInput rows="3" [formField]="eventForm.description"></textarea>
          <mat-hint>Qué llevar, costo, traslado, lo que tengan que saber</mat-hint>
          <mat-error>{{ eventForm.description().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <fieldset class="players">
          <legend class="group-label">Para quién</legend>
          <mat-checkbox [checked]="wholeSport()" (change)="setWholeSport($event.checked)">
            Todo el deporte
          </mat-checkbox>
          @if (!wholeSport()) {
            @for (c of data.categories; track c.id) {
              <mat-checkbox [checked]="selected().has(c.id)" (change)="toggle(c.id)">
                {{ c.name }}
              </mat-checkbox>
            }
            @if (categoriesError()) {
              <p class="error-text" role="alert">Elige al menos una categoría</p>
            }
          }
        </fieldset>
      </mat-dialog-content>

      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          {{ data.event ? 'Guardar' : 'Crear evento' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrls: ['../dialog-form.scss', '../match/match-dialog.scss', './sport-event-dialog.scss'],
})
export class SportEventDialog {
  protected readonly data = inject<SportEventDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<SportEventDialog, SportEvent>>(MatDialogRef);

  protected readonly today = startOfToday();
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<SportEventModel>(initialModel(this.data.event));
  protected readonly wholeSport = signal((this.data.event?.categories.length ?? 0) === 0);
  protected readonly selected = signal(
    new Set((this.data.event?.categories ?? []).map((c) => c.id)),
  );
  /** Se marcó "algunas categorías" pero ninguna, y se intentó guardar. */
  protected readonly categoriesError = signal(false);

  protected readonly eventForm = form(this.model, (path) => {
    required(path.title, { message: 'Escribe el nombre del evento' });
    minLength(path.title, SPORT_EVENT_LIMITS.titleMin, {
      message: `Al menos ${SPORT_EVENT_LIMITS.titleMin} caracteres`,
    });
    maxLength(path.title, SPORT_EVENT_LIMITS.titleMax, {
      message: `Como máximo ${SPORT_EVENT_LIMITS.titleMax} caracteres`,
    });
    labelRule(path.title);
    required(path.day, { message: 'Elige el día' });
    required(path.time, { message: 'Indica la hora' });
    validate(path.time, ({ value }) =>
      value() && !TIME.test(value()) ? { kind: 'time', message: 'Hora no válida' } : null,
    );
    validate(path.endTime, ({ value, valueOf }) => {
      if (!value()) return null;
      if (!TIME.test(value())) return { kind: 'time', message: 'Hora no válida' };
      const day = valueOf(path.day);
      const time = valueOf(path.time);
      const endDay = valueOf(path.endDay) ?? day;
      if (!day || !endDay || !TIME.test(time)) return null;
      return toUtcIso(endDay, value()) <= toUtcIso(day, time)
        ? { kind: 'endBeforeStart', message: 'Tiene que ser después del inicio' }
        : null;
    });
    validate(path.endDay, ({ value, valueOf }) => {
      const day = valueOf(path.day);
      return value() && day && value()! < day
        ? { kind: 'endBeforeStart', message: 'No puede ser antes del día del evento' }
        : null;
    });
    maxLength(path.location, SPORT_EVENT_LIMITS.locationMax, {
      message: `Como máximo ${SPORT_EVENT_LIMITS.locationMax} caracteres`,
    });
    freeTextRule(path.location);
    maxLength(path.description, SPORT_EVENT_LIMITS.descriptionMax, {
      message: `Como máximo ${SPORT_EVENT_LIMITS.descriptionMax} caracteres`,
    });
    freeTextRule(path.description);
  });

  protected readonly submitting = computed(() => this.eventForm().submitting());

  protected dayError(error: { kind: string; message?: string } | undefined): string {
    if (!error) return '';
    return error.message ?? DAY_ERRORS[error.kind] ?? 'Fecha no válida';
  }

  protected setWholeSport(whole: boolean): void {
    this.wholeSport.set(whole);
    this.categoriesError.set(false);
  }

  protected toggle(categoryId: string): void {
    this.categoriesError.set(false);
    this.selected.update((set) => {
      const next = new Set(set);
      if (!next.delete(categoryId)) next.add(categoryId);
      return next;
    });
  }

  private readonly submission: FormSubmitOptions<unknown, SportEventModel> = {
    action: async () => {
      this.error.set(null);
      // Solo las categorías que se ofrecen (una que dejó de estar activa no se puede volver a guardar)
      const categoryIds = this.wholeSport()
        ? []
        : this.data.categories.map((c) => c.id).filter((id) => this.selected().has(id));
      if (!this.wholeSport() && categoryIds.length === 0) {
        this.categoriesError.set(true);
        return undefined;
      }
      const { title, day, time, endDay, endTime, location, description } = this.model();
      const details: SportEventDetailsRequest = {
        categoryIds,
        title: title.trim(),
        description: description.trim() || null,
        startsAt: toUtcIso(day!, time),
        endsAt: endTime ? toUtcIso(endDay ?? day!, endTime) : null,
        location: location.trim() || null,
      };
      try {
        this.dialogRef.close(await firstValueFrom(this.data.save(details)));
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
    onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.eventForm, this.submission);
  }
}

const DAY_ERRORS: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
  matDatepickerMin: 'El evento no puede ser en el pasado',
};

function initialModel(event: SportEvent | undefined): SportEventModel {
  if (!event) {
    return {
      title: '',
      day: null,
      time: '',
      endDay: null,
      endTime: '',
      location: '',
      description: '',
    };
  }
  const start = splitLocal(event.startsAt);
  const end = event.endsAt ? splitLocal(event.endsAt) : null;
  return {
    title: event.title,
    day: start.day,
    time: start.time,
    // El día de fin solo si es otro
    endDay: end && end.day.getTime() !== start.day.getTime() ? end.day : null,
    endTime: end?.time ?? '',
    location: event.location ?? '',
    description: event.description ?? '',
  };
}
