import { debtor } from '../components/billing/billing.testing';
import { canVoidCharge, debtReminderMessage, formatBillingMonth, toBillingMonth } from './billing';

describe('debtReminderMessage', () => {
  const today = new Date(2026, 8, 5);

  it('lists the overdue months, the one still to come and the total', () => {
    expect(debtReminderMessage(debtor(), today)).toBe(
      'Hola, Juana. Te escribimos de Parque Sur para recordarte la cuota social.\n\n' +
        'Tienes cuotas vencidas: julio $ 11.500, agosto $ 10.500. La de septiembre ($ 11.500) vence el 10/09.\n\n' +
        'Total a pagar: $ 33.500.\n\n' +
        'Si ya pagaste, no tengas en cuenta este mensaje. ¡Gracias!',
    );
  });

  it('says "una cuota" for one, and the year for months of another year', () => {
    const message = debtReminderMessage(
      debtor({
        pendingCharges: [
          { month: '2025-12', dueDate: '2025-12-10', balance: 9000.5, isOverdue: true },
        ],
      }),
      today,
    );

    expect(message).toContain('Tienes una cuota vencida: diciembre 2025 $ 9.000,50.');
    expect(message).toContain('Total a pagar: $ 9.000,50.');
    expect(message).not.toContain('vence el');
  });

  it('uses only ordinary spaces (WhatsApp shows them as they come)', () => {
    expect(debtReminderMessage(debtor(), today)).not.toMatch(/ | /);
  });
});

describe('billing utils', () => {
  it('formats the billing month in Spanish', () => {
    expect(formatBillingMonth('2026-09')).toBe('Septiembre 2026');
    expect(formatBillingMonth('2025-12')).toBe('Diciembre 2025');
    expect(formatBillingMonth('raro')).toBe('raro');
  });

  it('turns a date into the API month', () => {
    expect(toBillingMonth(new Date(2026, 0, 31))).toBe('2026-01');
    expect(toBillingMonth(new Date(2026, 10, 1))).toBe('2026-11');
  });

  it('only voids charges without payments', () => {
    expect(canVoidCharge({ status: 'Pending', paidAmount: 0 })).toBe(true);
    expect(canVoidCharge({ status: 'PartiallyPaid', paidAmount: 10 })).toBe(false);
    expect(canVoidCharge({ status: 'Voided', paidAmount: 0 })).toBe(false);
    // Una cuota de $ 0 queda pagada sin pagos: se puede anular
    expect(canVoidCharge({ status: 'Paid', paidAmount: 0 })).toBe(true);
  });
});
