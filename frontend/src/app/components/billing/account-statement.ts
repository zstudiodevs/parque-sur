import { Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { Account, Charge, Payment } from '../../types/billing.type';
import {
  canVoidCharge,
  CHARGE_STATUS,
  formatBillingMonth,
  PAYMENT_METHODS,
} from '../../utils/billing';
import { formatIsoDate } from '../../utils/dates';
import { formatMoney } from '../../utils/money';

/**
 * Estado de cuenta de una afiliación: lo que se debe (vencido y total), las cuotas de cada mes con su detalle y los
 * pagos con los meses a los que se aplicaron. En `mode="admin"` cada cuota sin pagos y cada pago tienen "Anular".
 */
@Component({
  selector: 'app-account-statement',
  imports: [MatButtonModule, MatIconModule, MatMenuModule],
  templateUrl: './account-statement.html',
  styleUrls: ['../../pages/page.scss', './account-statement.scss'],
})
export class AccountStatement {
  readonly account = input.required<Account>();
  readonly mode = input<'member' | 'admin'>('member');

  readonly voidCharge = output<Charge>();
  readonly voidPayment = output<Payment>();

  protected readonly formatMoney = formatMoney;
  protected readonly formatIsoDate = formatIsoDate;
  protected readonly formatBillingMonth = formatBillingMonth;
  protected readonly chargeStatus = CHARGE_STATUS;
  protected readonly paymentMethods = PAYMENT_METHODS;
  protected readonly canVoidCharge = canVoidCharge;

  protected readonly isAdmin = computed(() => this.mode() === 'admin');
  /** Lo que todavía no venció (la cuota del mes en curso). */
  protected readonly notDue = computed(() => this.account().balance - this.account().overdueAmount);
  protected readonly upToDate = computed(() => this.account().balance === 0);

  protected appliedTo(payment: Payment): string {
    return payment.allocations
      .map((a) => `${formatBillingMonth(a.month)} (${formatMoney(a.amount)})`)
      .join(', ');
  }
}
