import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { BillingService } from '../../services/billing.service';
import { toApiErrorMessage } from '../../utils/api-errors';
import { formatBillingMonth } from '../../utils/billing';
import { formatMoney } from '../../utils/money';
import { StatCard } from '../stat-card/stat-card';

/**
 * Cuotas del mes en curso (panel de administración y listado de deudores): deuda vencida, socios que deben, lo
 * cobrado y lo que falta cobrar del mes. Carga su propio resumen y falla por separado.
 */
@Component({
  selector: 'app-billing-stats',
  imports: [StatCard],
  template: `
    @let s = value();
    <div class="stats">
      <app-stat-card
        label="Deuda vencida"
        icon="money_off"
        format="money"
        link="/admin/debtors"
        [value]="s?.overdueAmount ?? null"
        [hint]="s ? 'Cuotas que pasaron el día 10 sin pagar' : undefined"
        [tone]="(s?.overdueAmount ?? 0) > 0 ? 'attention' : 'default'"
        [loading]="stats.isLoading()"
        [error]="error()"
      />
      <app-stat-card
        label="Afiliaciones con deuda"
        icon="person_alert"
        link="/admin/debtors"
        [value]="s?.membershipsWithDebt ?? null"
        [hint]="s ? s.membershipsUpToDate + ' al día este mes' : undefined"
        [loading]="stats.isLoading()"
        [error]="error()"
      />
      <app-stat-card
        [label]="'Cobrado en ' + monthName()"
        icon="payments"
        format="money"
        [value]="s?.collected ?? null"
        [hint]="billedHint()"
        [loading]="stats.isLoading()"
        [error]="error()"
      />
      <app-stat-card
        [label]="'Falta cobrar de ' + monthName()"
        icon="hourglass_bottom"
        format="money"
        [value]="s?.pendingThisMonth ?? null"
        [loading]="stats.isLoading()"
        [error]="error()"
      />
    </div>
  `,
  styles: `
    .stats {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
      gap: var(--space-3);
    }

    @media (min-width: 1024px) {
      .stats {
        gap: var(--space-4);
      }
    }
  `,
})
export class BillingStats {
  private readonly billingService = inject(BillingService);

  protected readonly stats = rxResource({ stream: () => this.billingService.getStats() });

  protected readonly value = computed(() => (this.stats.hasValue() ? this.stats.value() : null));
  protected readonly error = computed(() => {
    const error = this.stats.error();
    return error ? toApiErrorMessage(error) : null;
  });
  /** "septiembre" (en minúscula: va dentro de la etiqueta). */
  protected readonly monthName = computed(() => {
    const month = this.value()?.month;
    return month ? formatBillingMonth(month).split(' ')[0].toLowerCase() : 'el mes';
  });
  protected readonly billedHint = computed(() => {
    const s = this.value();
    if (!s) return undefined;
    return s.isGenerated
      ? `De ${formatMoney(s.billed)} facturado`
      : 'Las cuotas del mes todavía no se generaron';
  });
}
