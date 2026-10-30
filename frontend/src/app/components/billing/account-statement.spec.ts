import { TestBed } from '@angular/core/testing';
import { Account } from '../../types/billing.type';
import { formatIsoDate } from '../../utils/dates';
import { formatMoney as formatMoneyRaw } from '../../utils/money';
import { AccountStatement } from './account-statement';
import { account, charge, payment } from './billing.testing';

async function render(value: Account, mode: 'member' | 'admin' = 'member') {
  await TestBed.configureTestingModule({ imports: [AccountStatement] }).compileComponents();
  const fixture = TestBed.createComponent(AccountStatement);
  fixture.componentRef.setInput('account', value);
  fixture.componentRef.setInput('mode', mode);
  await fixture.whenStable();
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

/** Intl separa el $ con un espacio duro; el texto se compara con los espacios normalizados. */
const formatMoney = (amount: number) => formatMoneyRaw(amount).replace(/\s+/g, ' ');

const text = (el: Element | null) => el?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

describe('AccountStatement', () => {
  it('shows the overdue debt and the total, then each month with its detail', async () => {
    const { el } = await render(account());

    expect(text(el.querySelector('.total.debt'))).toContain(formatMoney(19000));
    const [september, august] = [...el.querySelectorAll('.list')[0].querySelectorAll('li')];
    expect(text(september)).toContain('Septiembre 2026');
    expect(text(september)).toContain(`Venció el ${formatIsoDate('2026-09-10')}`);
    expect(text(september.querySelector('.badge'))).toBe('Vencida');
    expect(text(september.querySelector('.lines'))).toContain('Hockey · Juana Pérez');
    expect(text(august)).toContain(`Falta ${formatMoney(7500)}`);
    expect(text(august.querySelector('.lines'))).toContain(`Pagado${formatMoney(4000)}`);
  });

  it('tells when the account is up to date and what is not due yet', async () => {
    const upToDate = await render(account({ balance: 0, overdueAmount: 0 }));
    expect(text(upToDate.el.querySelector('.total.ok'))).toContain('Al día');
    TestBed.resetTestingModule();

    const notDue = await render(
      account({ balance: 11500, overdueAmount: 0, charges: [charge({ isOverdue: false })] }),
    );
    expect(notDue.el.querySelector('.total.debt')).toBeNull();
    expect(text(notDue.el)).toContain(`${formatMoney(11500)} todavía no vencen`);
    expect(text(notDue.el.querySelector('.badge'))).toBe('Pendiente');
  });

  it('says the state once: the badge, with the reason or the due date beside the month', async () => {
    const { el } = await render(
      account({
        charges: [
          charge({
            id: 'c-oct',
            month: '2026-10',
            status: 'Voided',
            isOverdue: false,
            voidReason: 'Bonificada',
          }),
          charge({ status: 'Paid', isOverdue: false, paidAmount: 11500, balance: 0 }),
        ],
      }),
    );

    const [voided, paid] = [...el.querySelectorAll('.list')[0].querySelectorAll('li')];
    expect(text(voided.querySelector('.badge'))).toBe('Anulada');
    expect(text(voided.querySelector('summary'))).toContain('Motivo: Bonificada');
    expect(text(voided).match(/Anulada/g)).toHaveLength(1);
    expect(text(paid.querySelector('.badge'))).toBe('Pagada');
    expect(text(paid.querySelector('summary'))).toContain(
      `Vencimiento: ${formatIsoDate('2026-09-10')}`,
    );
    expect(text(paid).match(/Pagada/g)).toHaveLength(1);
  });

  it('lists the payments with the months they paid', async () => {
    const { el } = await render(
      account({
        payments: [
          payment({ note: 'Comprobante 123' }),
          payment({ id: 'p0', status: 'Voided', voidReason: 'Rechazada', allocations: [] }),
        ],
      }),
    );
    const [active, voided] = [...el.querySelectorAll('.payment')];

    expect(text(active)).toContain('Transferencia');
    expect(text(active)).toContain(`Se aplicó a Agosto 2026 (${formatMoney(4000)})`);
    expect(text(active)).toContain('Comprobante 123');
    expect(voided.classList).toContain('voided');
    expect(text(voided)).toContain('Anulado: Rechazada');
  });

  it('shows empty states', async () => {
    const { el } = await render(
      account({ balance: 0, overdueAmount: 0, charges: [], payments: [] }),
    );

    expect(text(el)).toContain('Todavía no hay cuotas generadas.');
    expect(text(el)).toContain('Todavía no hay pagos registrados.');
  });

  it('only offers actions to admins: void charges without payments and active payments', async () => {
    const member = await render(account());
    expect(member.el.querySelectorAll('button[aria-label^="Acciones"]').length).toBe(0);
    TestBed.resetTestingModule();

    const { el, fixture } = await render(account(), 'admin');
    const buttons = [...el.querySelectorAll<HTMLButtonElement>('button[aria-label^="Acciones"]')];
    // Septiembre (sin pagos) y el pago; agosto ya tiene un pago aplicado
    expect(buttons.map((b) => b.getAttribute('aria-label'))).toEqual([
      'Acciones de la cuota de Septiembre 2026',
      `Acciones del pago del ${formatIsoDate('2026-09-20')}`,
    ]);

    const voided: string[] = [];
    fixture.componentInstance.voidCharge.subscribe((c) => voided.push(c.id));
    fixture.componentInstance.voidPayment.subscribe((p) => voided.push(p.id));
    buttons[0].click();
    await fixture.whenStable();
    document.querySelector<HTMLButtonElement>('.mat-mdc-menu-item')!.click();
    expect(voided).toEqual(['c-sep']);
  });
});
