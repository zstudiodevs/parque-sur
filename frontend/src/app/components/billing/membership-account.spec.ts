import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of, throwError } from 'rxjs';
import { BillingService } from '../../services/billing.service';
import { Account } from '../../types/billing.type';
import { account } from './billing.testing';
import { MembershipAccount } from './membership-account';

function billingService(
  getMine: () => unknown,
  getAccount = vi.fn().mockReturnValue(of(account())),
) {
  return { getMine: vi.fn(getMine), getAccount };
}

async function render(
  service: ReturnType<typeof billingService>,
  membershipId: string | null = null,
) {
  const dialog = { open: vi.fn() };
  const snackBar = { open: vi.fn() };
  await TestBed.configureTestingModule({
    imports: [MembershipAccount],
    providers: [
      { provide: BillingService, useValue: service },
      { provide: MatDialog, useValue: dialog },
      { provide: MatSnackBar, useValue: snackBar },
    ],
  }).compileComponents();
  const fixture = TestBed.createComponent(MembershipAccount);
  fixture.componentRef.setInput('membershipId', membershipId);
  await fixture.whenStable();
  return { fixture, el: fixture.nativeElement as HTMLElement, dialog, snackBar };
}

const httpError = (status: number) => throwError(() => new HttpErrorResponse({ status }));

describe('MembershipAccount', () => {
  it('shows the holder their account, without admin actions', async () => {
    const { el } = await render(billingService(() => of(account())));

    expect(el.querySelector('h2')?.textContent).toContain('Cuotas y pagos');
    expect(el.querySelector('app-account-statement')).not.toBeNull();
    expect(el.textContent).not.toContain('Registrar pago');
  });

  it('explains that the holder pays when the user is not the holder', async () => {
    const { el } = await render(billingService(() => httpError(403)));

    expect(el.textContent).toContain('Las cuotas las ve y las paga el titular');
    expect(el.querySelector('app-account-statement')).toBeNull();
  });

  it('shows nothing without a membership', async () => {
    const { el } = await render(billingService(() => httpError(404)));

    expect(el.querySelector('section')).toBeNull();
  });

  it('shows the error of other failures', async () => {
    const { el } = await render(billingService(() => httpError(500)));

    expect(el.querySelector('.alert')).not.toBeNull();
  });

  it('lets an admin register a payment and shows the updated account', async () => {
    const service = billingService(() => of(account()));
    const updated: Account = account({ balance: 0, overdueAmount: 0 });
    const { el, fixture, dialog, snackBar } = await render(service, 'm1');
    dialog.open.mockReturnValue({ afterClosed: () => of(updated) });

    const button = [...el.querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes('Registrar pago'),
    )!;
    button.click();
    await fixture.whenStable();

    expect(service.getAccount).toHaveBeenCalledWith('m1');
    expect(service.getMine).not.toHaveBeenCalled();
    expect(dialog.open.mock.calls[0][1].data.balance).toBe(19000);
    expect(snackBar.open).toHaveBeenCalledWith('Pago registrado', undefined, { duration: 3000 });
    expect(el.querySelector('.total.ok')).not.toBeNull();
  });

  it('offers to generate only the months without a charge', async () => {
    const { el, fixture, dialog } = await render(
      billingService(() => of(account())),
      'm1',
    );
    dialog.open.mockReturnValue({ afterClosed: () => of(undefined) });

    [...el.querySelectorAll<HTMLButtonElement>('button')]
      .find((b) => b.textContent?.includes('Generar cuota'))!
      .click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1].data.existingMonths).toEqual(['2026-09', '2026-08']);
  });

  it('disables registering a payment when nothing is owed', async () => {
    const service = billingService(
      () => of(account()),
      vi.fn().mockReturnValue(of(account({ balance: 0, overdueAmount: 0 }))),
    );
    const { el } = await render(service, 'm1');

    const button = [...el.querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes('Registrar pago'),
    )!;
    expect(button.disabled).toBe(true);
  });
});
