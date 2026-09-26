import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';

const FULL = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 0 });
const ONE_DECIMAL = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 1 });

/**
 * Cifra de un indicador: con separador de miles y, desde 10.000, abreviada ("12,9 mil", "1,2 M").
 * No usa `notation: 'compact'`: según la versión de ICU, es-AR da "mil" o "k".
 */
export function formatStat(value: number): string {
  const abs = Math.abs(value);
  if (abs >= 1_000_000) return `${ONE_DECIMAL.format(value / 1_000_000)} M`;
  if (abs >= 10_000) return `${ONE_DECIMAL.format(value / 1_000)} mil`;
  return FULL.format(value);
}

/**
 * Indicador del panel: etiqueta, cifra y un texto opcional debajo. Con `link`, la tarjeta entera navega.
 * Mientras `loading` muestra un esqueleto; con `error` muestra "—" y el mensaje en lugar del texto.
 * `tone="attention"` la resalta (p. ej. hay pendientes por revisar).
 *
 * `<app-stat-card label="Socios activos" icon="groups" [value]="n" hint="En 12 afiliaciones" link="/admin/memberships" />`
 */
@Component({
  selector: 'app-stat-card',
  imports: [MatIconModule, NgTemplateOutlet, RouterLink],
  template: `
    @if (link(); as link) {
      <a
        class="card"
        [class.attention]="tone() === 'attention'"
        [routerLink]="link"
        [queryParams]="queryParams()"
        [attr.aria-busy]="loading()"
      >
        <ng-container [ngTemplateOutlet]="body" />
        <mat-icon class="chevron" aria-hidden="true">chevron_right</mat-icon>
      </a>
    } @else {
      <div class="card" [class.attention]="tone() === 'attention'" [attr.aria-busy]="loading()">
        <ng-container [ngTemplateOutlet]="body" />
      </div>
    }

    <ng-template #body>
      <div class="label">
        @if (icon(); as icon) {
          <mat-icon aria-hidden="true">{{ icon }}</mat-icon>
        }
        <span>{{ label() }}</span>
      </div>

      @if (loading()) {
        <span class="skeleton value-skeleton"></span>
        <span class="skeleton hint-skeleton"></span>
      } @else {
        <strong class="value" [attr.title]="fullValue()">{{ displayValue() }}</strong>
        @if (error(); as error) {
          <span class="hint error">{{ error }}</span>
        } @else if (hint(); as hint) {
          <span class="hint">{{ hint }}</span>
        }
      }
    </ng-template>
  `,
  styleUrl: './stat-card.scss',
})
export class StatCard {
  readonly label = input.required<string>();
  readonly value = input<number | null>(null);
  /** Nombre de un icono de Material Symbols. */
  readonly icon = input<string>();
  readonly hint = input<string>();
  /** Ruta a la que lleva la tarjeta (p. ej. el listado filtrado). */
  readonly link = input<string | readonly unknown[]>();
  /** Filtros del listado al que lleva `link`. */
  readonly queryParams = input<Record<string, string>>();
  readonly loading = input(false);
  readonly tone = input<'default' | 'attention'>('default');
  /** Mensaje si no se pudo obtener la cifra. */
  readonly error = input<string | null>(null);

  protected readonly displayValue = computed(() => {
    const value = this.value();
    return this.error() || value === null ? '—' : formatStat(value);
  });

  /** Cifra completa como tooltip cuando se muestra abreviada. */
  protected readonly fullValue = computed(() => {
    const value = this.value();
    return value !== null && Math.abs(value) >= 10_000 ? FULL.format(value) : null;
  });
}
