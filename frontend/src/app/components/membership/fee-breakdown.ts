import { Component, computed, input } from '@angular/core';
import { Membership } from '../../types/membership.type';
import { describePlan } from '../../utils/membership';
import { formatMoney } from '../../utils/money';

/**
 * Detalle de la cuota mensual de una afiliación: cuota social del plan + arancel de cada deporte activo = total. Lo
 * bonificado se muestra tachado, con la etiqueta, y no suma al total (que ya viene calculado de la API).
 */
@Component({
  selector: 'app-fee-breakdown',
  template: `
    <dl class="breakdown">
      <div>
        <dt>Cuota social · {{ planLabel() }}</dt>
        @if (membership().plan.isBonified) {
          <dd class="bonified">
            <span class="label">Bonificada</span>
            @if (membership().currentFee; as fee) {
              <s>{{ formatMoney(fee.amount) }}</s>
            }
          </dd>
        } @else {
          <dd>{{ planFee() }}</dd>
        }
      </div>
      @for (line of sportLines(); track line.enrollmentId) {
        <div>
          <dt>{{ line.sportName }} · {{ line.memberName }}</dt>
          @if (line.isBonified) {
            <dd class="bonified">
              <span class="label">Bonificado</span>
              @if (line.amount !== null) {
                <s>{{ formatMoney(line.amount) }}</s>
              }
            </dd>
          } @else {
            <dd>{{ line.amount === null ? 'Sin arancel' : formatMoney(line.amount) }}</dd>
          }
        </div>
      }
      <div class="total">
        <dt>Total mensual</dt>
        <dd>{{ formatMoney(membership().monthlyTotal) }}</dd>
      </div>
    </dl>
  `,
  styles: `
    .breakdown {
      display: flex;
      flex-direction: column;
      gap: var(--space-1);
      margin: 0;
      font-size: 0.875rem;

      div {
        display: flex;
        justify-content: space-between;
        gap: var(--space-3);
      }

      dt {
        color: var(--mat-sys-on-surface-variant);
      }

      dd {
        margin: 0;
        font-variant-numeric: tabular-nums;
        white-space: nowrap;
      }

      .bonified {
        display: flex;
        align-items: baseline;
        gap: var(--space-2);

        s {
          color: var(--mat-sys-on-surface-variant);
        }
      }

      .label {
        color: var(--mat-sys-primary);
        font-size: 0.75rem;
        font-weight: 600;
      }
    }

    .total {
      margin-top: var(--space-1);
      padding-top: var(--space-2);
      border-top: 1px solid var(--mat-sys-outline-variant);
      font-weight: 600;

      dt {
        color: inherit;
      }
    }
  `,
})
export class FeeBreakdown {
  readonly membership = input.required<Membership>();

  protected readonly formatMoney = formatMoney;
  protected readonly planLabel = computed(() => describePlan(this.membership().plan));
  protected readonly planFee = computed(() => {
    const fee = this.membership().currentFee;
    return fee ? formatMoney(fee.amount) : 'Sin cuota';
  });
  protected readonly sportLines = computed(() => {
    const { sportFees, members } = this.membership();
    return sportFees.map((fee) => ({
      ...fee,
      memberName: members.find((m) => m.id === fee.memberId)?.firstName ?? '',
    }));
  });
}
