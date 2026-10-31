import { Account, Charge, Debtor, Payment } from '../../types/billing.type';

/** Debe julio y agosto (vencidas) y septiembre, que vence el 10/09. */
export function debtor(overrides: Partial<Debtor> = {}): Debtor {
  return {
    membershipId: 'm1',
    holderUserId: 'u1',
    holderName: 'Juana Pérez',
    holderFirstName: 'Juana',
    holderEmail: 'juana@parquesur.test',
    holderPhoneNumber: '+5491123456789',
    holderWhatsAppConsent: true,
    overdueCount: 2,
    overdueAmount: 22000,
    oldestDueDate: '2026-07-10',
    pendingCharges: [
      { month: '2026-07', dueDate: '2026-07-10', balance: 11500, isOverdue: true },
      { month: '2026-08', dueDate: '2026-08-10', balance: 10500, isOverdue: true },
      { month: '2026-09', dueDate: '2026-09-10', balance: 11500, isOverdue: false },
    ],
    ...overrides,
  };
}

/** Datos de prueba de Billing (no en un `.spec.ts`: importar un spec desde otro duplica sus tests). */
export function charge(overrides: Partial<Charge> = {}): Charge {
  return {
    id: 'c-sep',
    month: '2026-09',
    dueDate: '2026-09-10',
    total: 11500,
    paidAmount: 0,
    balance: 11500,
    status: 'Pending',
    isOverdue: true,
    lines: [
      { kind: 'Plan', description: 'Cuota social · Individual', amount: 10000 },
      { kind: 'Sport', description: 'Hockey · Juana Pérez', amount: 1500 },
    ],
    voidReason: null,
    ...overrides,
  };
}

export function payment(overrides: Partial<Payment> = {}): Payment {
  return {
    id: 'p1',
    amount: 4000,
    paidOn: '2026-09-20',
    method: 'Transfer',
    note: null,
    status: 'Active',
    voidReason: null,
    registeredAt: '2026-09-20T15:00:00Z',
    allocations: [{ chargeId: 'c-aug', month: '2026-08', amount: 4000 }],
    ...overrides,
  };
}

/** Debe agosto (pagó 4.000 de 11.500) y septiembre, todo vencido. */
export function account(overrides: Partial<Account> = {}): Account {
  return {
    membershipId: 'm1',
    holderUserId: 'u1',
    holderName: 'Juana Pérez',
    balance: 19000,
    overdueAmount: 19000,
    charges: [
      charge(),
      charge({
        id: 'c-aug',
        month: '2026-08',
        dueDate: '2026-08-10',
        paidAmount: 4000,
        balance: 7500,
        status: 'PartiallyPaid',
      }),
    ],
    payments: [payment()],
    ...overrides,
  };
}
