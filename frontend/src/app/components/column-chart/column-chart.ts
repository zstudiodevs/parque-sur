import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/** Una columna del gráfico. `title` es el texto del tooltip (si no, "etiqueta: valor"). */
export interface ColumnItem {
  id: string;
  label: string;
  value: number;
  title?: string;
}

const NUMBER = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 0 });
const SKELETON_COLUMNS = 6;

/**
 * Columnas verticales de una sola serie a lo largo del tiempo (sin leyenda: el título la nombra). Cada columna es
 * proporcional al máximo y lleva su cifra encima; la última (el período en curso) va en el color de acento y el
 * resto, atenuadas. Mientras `loading` muestra columnas esqueleto; con `error`, el mensaje.
 *
 * `<app-column-chart ariaLabel="Altas por mes" [items]="items" />`
 */
@Component({
  selector: 'app-column-chart',
  imports: [MatIconModule],
  template: `
    @if (error(); as error) {
      <p class="message">
        <mat-icon aria-hidden="true">error</mat-icon>
        {{ error }}
      </p>
    } @else {
      <ul class="chart" [attr.aria-label]="ariaLabel()" [attr.aria-busy]="loading()">
        @for (column of columns(); track column.id; let last = $last) {
          <li class="column" [class.current]="last" [attr.title]="column.tooltip">
            <span class="value">{{ loading() ? '' : column.valueText }}</span>
            <span class="area" aria-hidden="true">
              <span
                class="bar"
                [class.skeleton]="loading()"
                [style.height.%]="column.percent"
              ></span>
            </span>
            <span class="label">{{ column.label }}</span>
            <span class="visually-hidden">: {{ column.valueText }}</span>
          </li>
        }
      </ul>
    }
  `,
  styleUrl: './column-chart.scss',
})
export class ColumnChart {
  readonly items = input.required<readonly ColumnItem[]>();
  readonly ariaLabel = input<string>();
  readonly loading = input(false);
  readonly error = input<string | null>(null);

  protected readonly columns = computed(() => {
    // Cargando sin datos todavía: columnas esqueleto
    const items: readonly ColumnItem[] =
      this.loading() && this.items().length === 0
        ? Array.from({ length: SKELETON_COLUMNS }, (_, i) => ({ id: `s${i}`, label: '', value: 0 }))
        : this.items();
    const max = Math.max(0, ...items.map((item) => item.value));
    return items.map((item) => {
      const valueText = NUMBER.format(item.value);
      return {
        ...item,
        valueText,
        tooltip: item.title ?? `${item.label}: ${valueText}`,
        // Esqueleto a media altura; un valor > 0 siempre se ve (mínimo 2%)
        percent: this.loading()
          ? 50
          : max > 0 && item.value > 0
            ? Math.max((item.value / max) * 100, 2)
            : 0,
      };
    });
  });
}
