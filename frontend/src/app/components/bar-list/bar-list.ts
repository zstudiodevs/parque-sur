import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';

/** Una fila del gráfico. `valueLabel` es la cifra ya formateada (si no, se muestra `value`). */
export interface BarItem {
  id: string;
  label: string;
  value: number;
  valueLabel?: string;
  /** Texto secundario debajo de la barra (p. ej. "3 inscriptos × $ 15.000"). */
  detail?: string;
  link?: string | readonly unknown[];
}

const NUMBER = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 0 });

/**
 * Barras horizontales de una sola serie (sin leyenda: el título de la sección la nombra). Cada barra es
 * proporcional al máximo de la lista y lleva su cifra rotulada; el orden es el de `items`.
 * Mientras `loading` muestra filas esqueleto; con `error`, el mensaje.
 *
 * `<app-bar-list ariaLabel="Ingreso por plan" [items]="items" emptyText="Sin afiliaciones activas" />`
 */
@Component({
  selector: 'app-bar-list',
  imports: [MatIconModule, RouterLink],
  template: `
    @if (loading()) {
      <div class="rows" aria-busy="true">
        @for (i of [1, 2, 3]; track i) {
          <div class="row">
            <span class="skeleton text"></span>
            <span class="skeleton track"></span>
          </div>
        }
      </div>
    } @else if (error(); as error) {
      <p class="message error">
        <mat-icon aria-hidden="true">error</mat-icon>
        {{ error }}
      </p>
    } @else if (rows().length === 0) {
      <p class="message">{{ emptyText() }}</p>
    } @else {
      <ul class="rows" [attr.aria-label]="ariaLabel()">
        @for (row of rows(); track row.id) {
          <li class="row" [attr.title]="row.label + ': ' + row.valueText">
            <div class="head">
              @if (row.link; as link) {
                <a class="label" [routerLink]="link">{{ row.label }}</a>
              } @else {
                <span class="label">{{ row.label }}</span>
              }
              <span class="value">{{ row.valueText }}</span>
            </div>
            <span class="track" aria-hidden="true">
              <span class="bar" [style.width.%]="row.percent"></span>
            </span>
            @if (row.detail) {
              <span class="detail">{{ row.detail }}</span>
            }
          </li>
        }
      </ul>
    }
  `,
  styleUrl: './bar-list.scss',
})
export class BarList {
  readonly items = input.required<readonly BarItem[]>();
  readonly ariaLabel = input<string>();
  readonly emptyText = input('Sin datos');
  readonly loading = input(false);
  readonly error = input<string | null>(null);

  protected readonly rows = computed(() => {
    const items = this.items();
    const max = Math.max(0, ...items.map((item) => item.value));
    return items.map((item) => ({
      ...item,
      valueText: item.valueLabel ?? NUMBER.format(item.value),
      // Proporcional al máximo; un valor > 0 siempre se ve (mínimo 1%)
      percent: max > 0 && item.value > 0 ? Math.max((item.value / max) * 100, 1) : 0,
    }));
  });
}
