import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom, Observable } from 'rxjs';
import { Match } from '../../types/match.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { CallablePlayer } from './match-dialog';

export interface CallupsDialogData {
  /** Jugadores de la categoría (y los ya citados que dejaron de serlo, para poder sacarlos). */
  players: CallablePlayer[];
  /** Los citados hoy. */
  selected: string[];
  save: (memberIds: string[]) => Observable<Match>;
}

/** Elige a los citados de un partido (los que se sacan dejan de estarlo). Se cierra con el partido. */
@Component({
  selector: 'app-callups-dialog',
  imports: [
    MatButtonModule,
    MatCheckboxModule,
    MatDialogModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  template: `
    <h2 mat-dialog-title>Citación</h2>
    <mat-dialog-content>
      @if (error(); as message) {
        <div class="alert" role="alert">
          <mat-icon>error</mat-icon>
          <span>{{ message }}</span>
        </div>
      }
      <p class="group-label">
        {{ selected().size }} de {{ data.players.length }} citados. Los nuevos reciben un aviso, y
        también los que dejan de estar citados.
      </p>
      @for (p of data.players; track p.memberId) {
        <mat-checkbox [checked]="selected().has(p.memberId)" (change)="toggle(p.memberId)">
          {{ p.name }}
        </mat-checkbox>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close [disabled]="saving()">Cancelar</button>
      <button mat-flat-button type="button" [disabled]="saving()" (click)="save()">
        @if (saving()) {
          <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
        }
        Guardar citación
      </button>
    </mat-dialog-actions>
  `,
  styleUrl: '../dialog-form.scss',
})
export class CallupsDialog {
  protected readonly data = inject<CallupsDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CallupsDialog, Match>>(MatDialogRef);

  protected readonly selected = signal(new Set(this.data.selected));
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected toggle(memberId: string): void {
    this.selected.update((set) => {
      const next = new Set(set);
      if (!next.delete(memberId)) next.add(memberId);
      return next;
    });
  }

  protected async save(): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    try {
      this.dialogRef.close(await firstValueFrom(this.data.save([...this.selected()])));
    } catch (error) {
      this.error.set(toApiErrorMessage(error));
    } finally {
      this.saving.set(false);
    }
  }
}
