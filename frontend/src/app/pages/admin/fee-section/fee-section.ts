import { Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { Fee } from '../../../types/fee.type';
import { formatIsoDate, startOfToday, toIsoDate } from '../../../utils/dates';
import { formatMoney } from '../../../utils/money';

type FeeStatus = 'current' | 'scheduled' | 'past';

/**
 * Sección "monto mensual con vigencia" (aranceles de deportes, cuotas de planes): el vigente destacado y el
 * historial con su estado. Solo presenta: agregar y quitar los resuelve la pantalla (`add`, `remove`).
 */
@Component({
  selector: 'app-fee-section',
  imports: [MatButtonModule, MatIconModule],
  templateUrl: './fee-section.html',
  styleUrls: ['../../page.scss', './fee-section.scss'],
})
export class FeeSection {
  /** Título de la sección ("Arancel mensual", "Cuota mensual"). */
  readonly heading = input.required<string>();
  /** Texto del botón de alta ("Nuevo arancel"). */
  readonly addLabel = input.required<string>();
  /** Texto destacado cuando no hay ninguno vigente ("Sin arancel"). */
  readonly noneLabel = input.required<string>();
  /** Ayuda cuando no hay ninguno vigente ni programado. */
  readonly emptyHint = input.required<string>();
  readonly currentFee = input<Fee | null>(null);
  /** Historial, del más reciente al más antiguo (como lo devuelve la API). */
  readonly fees = input<Fee[]>([]);

  readonly add = output<void>();
  /** Solo se emite para montos programados (los únicos que se pueden quitar). */
  readonly remove = output<Fee>();

  protected readonly formatMoney = formatMoney;
  protected readonly formatIsoDate = formatIsoDate;

  protected readonly rows = computed(() => {
    const currentId = this.currentFee()?.id;
    const today = toIsoDate(startOfToday());
    return this.fees().map((fee) => ({
      ...fee,
      status: (fee.id === currentId
        ? 'current'
        : fee.validFrom > today
          ? 'scheduled'
          : 'past') as FeeStatus,
    }));
  });

  /** Próximo programado (el historial viene del más reciente al más antiguo). */
  protected readonly nextFee = computed(() =>
    this.rows()
      .filter((fee) => fee.status === 'scheduled')
      .at(-1),
  );
}
