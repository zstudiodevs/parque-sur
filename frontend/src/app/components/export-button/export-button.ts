import { Component, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Observable } from 'rxjs';
import { exportFileName, saveFile } from '../../utils/download';

/**
 * "Exportar a Excel": baja la planilla que arma la API con los filtros aplicados (todas las filas, no solo la página)
 * y la guarda como `{fileName}-aaaa-mm-dd.xlsx`.
 */
@Component({
  selector: 'app-export-button',
  imports: [MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  template: `
    <button
      mat-stroked-button
      type="button"
      [disabled]="busy() || disabled()"
      [attr.aria-busy]="busy()"
      (click)="export()"
    >
      @if (busy()) {
        <mat-spinner diameter="18" aria-hidden="true" />
      } @else {
        <mat-icon>download</mat-icon>
      }
      Exportar a Excel
    </button>
  `,
  styles: `
    mat-spinner {
      display: inline-block;
      margin-right: var(--space-2);
      vertical-align: middle;
    }
  `,
})
export class ExportButton {
  private readonly snackBar = inject(MatSnackBar);

  /** La descarga con los filtros actuales (se llama en cada clic). */
  readonly download = input.required<() => Observable<Blob>>();
  /** Nombre base del archivo, sin fecha ni extensión. */
  readonly fileName = input.required<string>();
  readonly disabled = input(false);

  protected readonly busy = signal(false);

  protected export(): void {
    this.busy.set(true);
    this.download()().subscribe({
      next: (blob) => {
        saveFile(blob, exportFileName(this.fileName()));
        this.busy.set(false);
      },
      error: () => {
        this.busy.set(false);
        this.snackBar.open('No se pudo exportar. Vuelve a intentarlo.', 'Cerrar', {
          duration: 6000,
        });
      },
    });
  }
}
