import { Component, computed, inject, signal } from '@angular/core';
import {
  form,
  FormField,
  FormSubmitOptions,
  maxLength,
  minLength,
  required,
  submit,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom } from 'rxjs';
import { SportsService } from '../../../services/sports.service';
import { Sport } from '../../../types/sport.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { labelRule } from '../../../utils/safe-text';
import { SPORT_LIMITS as L } from '../../../utils/validation';

export interface SportDialogData {
  /** Deporte a renombrar; sin él, el diálogo crea uno nuevo. */
  sport?: Sport;
}

interface SportModel {
  name: string;
}

/** Alta o cambio de nombre de un deporte. Se cierra con el deporte guardado. */
@Component({
  selector: 'app-sport-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  template: `
    <h2 mat-dialog-title>{{ data.sport ? 'Renombrar deporte' : 'Nuevo deporte' }}</h2>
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
          <input
            matInput
            autocomplete="off"
            placeholder="Hockey, Básquet…"
            [formField]="sportForm.name"
          />
          <mat-error>{{ sportForm.name().errors()[0]?.message }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          {{ data.sport ? 'Guardar' : 'Crear' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class SportDialog {
  protected readonly data = inject<SportDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<SportDialog, Sport>>(MatDialogRef);
  private readonly sportsService = inject(SportsService);

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<SportModel>({ name: this.data.sport?.name ?? '' });

  protected readonly sportForm = form(this.model, (path) => {
    required(path.name, { message: 'Introduce un nombre' });
    minLength(path.name, L.sportName.min, { message: `Mínimo ${L.sportName.min} caracteres` });
    maxLength(path.name, L.sportName.max, { message: `Máximo ${L.sportName.max} caracteres` });
    labelRule(path.name);
  });

  protected readonly submitting = computed(() => this.sportForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, SportModel> = {
    action: async () => {
      this.error.set(null);
      const request = { name: this.model().name.trim() };
      const sport = this.data.sport;
      try {
        const saved = await firstValueFrom(
          sport
            ? this.sportsService.updateSport(sport.id, request)
            : this.sportsService.createSport(request),
        );
        this.dialogRef.close(saved);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.sportForm, this.submission);
  }
}
