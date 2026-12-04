import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { CATEGORY_GENDER_OPTIONS, CategoryGender, Sport } from '../../types/sport.type';
import { formatMoney } from '../../utils/money';
import { describeAgeRange } from '../../utils/sports';

const GENDER_LABELS = Object.fromEntries(
  CATEGORY_GENDER_OPTIONS.map((o) => [o.value, o.label]),
) as Record<CategoryGender, string>;

/**
 * Deportes del club para quien todavía no se inscribió: cada deporte activo con su arancel mensual (lo que suma a
 * la cuota) y sus categorías activas (género y edades deportivas). Solo muestra; inscribirse se hace desde
 * "Mi afiliación".
 */
@Component({
  selector: 'app-sports-catalog',
  imports: [MatIconModule],
  template: `
    @if (items().length === 0) {
      <p class="muted">Todavía no hay deportes disponibles. Consulta en la secretaría del club.</p>
    } @else {
      <ul class="sports" aria-label="Deportes del club">
        @for (sport of items(); track sport.id) {
          <li class="sport surface">
            <div class="sport-header">
              <h3>{{ sport.name }}</h3>
              <span class="fee">
                @if (sport.fee !== null) {
                  +&nbsp;{{ money(sport.fee) }}<span class="muted">&nbsp;/ mes</span>
                } @else {
                  <span class="muted">Arancel a confirmar</span>
                }
              </span>
            </div>
            @if (sport.categories.length) {
              <ul class="categories">
                @for (category of sport.categories; track category.id) {
                  <li>
                    <strong>{{ category.name }}</strong>
                    <span class="muted">{{ category.detail }}</span>
                  </li>
                }
              </ul>
            } @else {
              <p class="muted small">Sin categorías abiertas por ahora.</p>
            }
          </li>
        }
      </ul>
    }
  `,
  styleUrls: ['../../pages/page.scss', './sports-catalog.scss'],
})
export class SportsCatalog {
  readonly sports = input.required<readonly Sport[]>();

  protected readonly money = formatMoney;
  protected readonly items = computed(() =>
    this.sports()
      .filter((s) => s.isActive)
      .map((s) => ({
        id: s.id,
        name: s.name,
        fee: s.currentFee?.amount ?? null,
        categories: s.categories
          .filter((c) => c.isActive)
          .map((c) => ({
            id: c.id,
            name: c.name,
            detail: `${GENDER_LABELS[c.gender]} · ${describeAgeRange(c.minAge, c.maxAge)}`,
          })),
      })),
  );
}
