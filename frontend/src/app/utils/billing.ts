import { ChargeStatus, Debtor, PaymentMethod } from '../types/billing.type';
import { DATE_LOCALE } from './dates';
import { formatMoney } from './money';

/** Etiqueta y tono del badge de cada estado de una cuota (tonos de `page.scss`). */
export const CHARGE_STATUS: Record<
  ChargeStatus,
  { label: string; tone: 'positive' | 'pending' | 'negative' | '' }
> = {
  Pending: { label: 'Pendiente', tone: 'pending' },
  PartiallyPaid: { label: 'Pago parcial', tone: 'pending' },
  Paid: { label: 'Pagada', tone: 'positive' },
  Voided: { label: 'Anulada', tone: '' },
};

export const PAYMENT_METHODS: Record<PaymentMethod, string> = {
  Cash: 'Efectivo',
  Transfer: 'Transferencia',
  Other: 'Otro',
};

const MONTH_FORMAT = new Intl.DateTimeFormat(DATE_LOCALE, { month: 'long', year: 'numeric' });

/** `2026-09` → "Septiembre 2026". */
export function formatBillingMonth(month: string): string {
  const [year, monthNumber] = month.split('-').map(Number);
  if (!year || !monthNumber) return month;
  const text = MONTH_FORMAT.format(new Date(year, monthNumber - 1, 1)).replace(' de ', ' ');
  return text.charAt(0).toUpperCase() + text.slice(1);
}

/** El mes de una fecha como lo espera la API (`yyyy-MM`). */
export function toBillingMonth(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`;
}

const MONTH_NAME_FORMAT = new Intl.DateTimeFormat(DATE_LOCALE, { month: 'long' });

/**
 * El recordatorio de la cuota social que el Admin le manda al titular por WhatsApp: las cuotas vencidas por mes, la
 * que todavía no venció y el total. Los meses de otro año llevan el año ("diciembre 2025").
 */
export function debtReminderMessage(debtor: Debtor, today = new Date()): string {
  // Intl separa el $ con un espacio duro: en el mensaje, uno común
  const money = (amount: number) => formatMoney(amount).replace(/\s/g, ' ');
  const monthName = (month: string) => {
    const [year, monthNumber] = month.split('-').map(Number);
    const name = MONTH_NAME_FORMAT.format(new Date(year, monthNumber - 1, 1));
    return year === today.getFullYear() ? name : `${name} ${year}`;
  };
  const describe = (c: { month: string; balance: number }) =>
    `${monthName(c.month)} ${money(c.balance)}`;

  const overdue = debtor.pendingCharges.filter((c) => c.isOverdue);
  const upcoming = debtor.pendingCharges.filter((c) => !c.isOverdue);
  const total =
    debtor.pendingCharges.reduce((sum, c) => sum + c.balance, 0) || debtor.overdueAmount;

  const debt =
    overdue.length === 1
      ? `Tienes una cuota vencida: ${describe(overdue[0])}.`
      : overdue.length > 1
        ? `Tienes cuotas vencidas: ${overdue.map(describe).join(', ')}.`
        : `Tienes cuotas vencidas por ${money(debtor.overdueAmount)}.`;
  const next = upcoming.map((c) => {
    const [, month, day] = c.dueDate.split('-');
    return `La de ${monthName(c.month)} (${money(c.balance)}) vence el ${day}/${month}.`;
  });

  return [
    `Hola, ${debtor.holderFirstName || debtor.holderName}. Te escribimos de Parque Sur para recordarte la cuota social.`,
    [debt, ...next].join(' '),
    `Total a pagar: ${money(total)}.`,
    'Si ya pagaste, no tengas en cuenta este mensaje. ¡Gracias!',
  ].join('\n\n');
}

/** Una cuota sin pagos aplicados se puede anular. */
export function canVoidCharge(charge: { status: ChargeStatus; paidAmount: number }): boolean {
  return charge.status !== 'Voided' && charge.paidAmount === 0;
}
