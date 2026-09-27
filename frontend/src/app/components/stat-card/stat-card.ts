import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { formatMoney } from '../../utils/money';

const FULL = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 0 });
const ONE_DECIMAL = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 1 });

/** `hours`: la cifra son horas y se muestra como duración ("5 h", "2,5 días"). */
export type StatFormat = 'number' | 'money' | 'hours';

/** Variación respecto de otro período. `goodWhen` dice si subir es bueno (altas) o malo (bajas). */
export interface StatDelta {
  value: number;
  /** Con qué se compara, p. ej. "vs agosto". */
  label: string;
  goodWhen: 'up' | 'down';
}

/**
 * Cifra de un indicador. Números: con separador de miles y, desde 10.000, abreviados ("12,9 mil", "1,2 M").
 * Montos: en pesos sin decimales y abreviados solo desde el millón ("$ 245.000", "$ 1,2 M").
 * No usa `notation: 'compact'`: según la versión de ICU, es-AR da "mil" o "k".
 */
export function formatStat(value: number, format: StatFormat = 'number'): string {
  const abs = Math.abs(value);
  if (format === 'hours') {
    if (abs < 1) return 'Menos de 1 h';
    return abs < 48 ? `${FULL.format(value)} h` : `${ONE_DECIMAL.format(value / 24)} días`;
  }
  if (format === 'money') {
    return abs >= 1_000_000
      ? `$ ${ONE_DECIMAL.format(value / 1_000_000)} M`
      : formatMoney(Math.round(value));
  }
  if (abs >= 1_000_000) return `${ONE_DECIMAL.format(value / 1_000_000)} M`;
  if (abs >= 10_000) return `${ONE_DECIMAL.format(value / 1_000)} mil`;
  return FULL.format(value);
}

/** La cifra se muestra abreviada: el tooltip lleva la completa. */
function isAbbreviated(value: number, format: StatFormat): boolean {
  if (format === 'hours') return false;
  return Math.abs(value) >= (format === 'money' ? 1_000_000 : 10_000);
}

/**
 * Indicador del panel: etiqueta, cifra y un texto opcional debajo. Con `link`, la tarjeta entera navega.
 * Mientras `loading` muestra un esqueleto; con `error` muestra "—" y el mensaje en lugar del texto.
 * `tone="attention"` la resalta (p. ej. hay pendientes por revisar). `delta` muestra la variación con flecha y texto
 * (el color, según si la dirección es buena o mala, nunca va solo).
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
        @if (!error() && deltaView(); as delta) {
          <span class="delta" [class]="delta.tone">
            <mat-icon aria-hidden="true">{{ delta.icon }}</mat-icon>
            {{ delta.text }}
          </span>
        }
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
  readonly format = input<StatFormat>('number');
  readonly delta = input<StatDelta | null>(null);
  /** Mensaje si no se pudo obtener la cifra. */
  readonly error = input<string | null>(null);

  protected readonly deltaView = computed(() => {
    const delta = this.delta();
    if (!delta) return null;
    const { value, label, goodWhen } = delta;
    if (value === 0) return { icon: 'remove', text: `Igual ${label}`, tone: 'delta neutral' };
    const good = value > 0 === (goodWhen === 'up');
    return {
      icon: value > 0 ? 'arrow_upward' : 'arrow_downward',
      text: `${value > 0 ? '+' : '−'}${FULL.format(Math.abs(value))} ${label}`,
      tone: `delta ${good ? 'good' : 'bad'}`,
    };
  });

  protected readonly displayValue = computed(() => {
    const value = this.value();
    return this.error() || value === null ? '—' : formatStat(value, this.format());
  });

  /** Cifra completa como tooltip cuando se muestra abreviada. */
  protected readonly fullValue = computed(() => {
    const value = this.value();
    if (value === null || !isAbbreviated(value, this.format())) return null;
    return this.format() === 'money' ? formatMoney(value) : FULL.format(value);
  });
}
