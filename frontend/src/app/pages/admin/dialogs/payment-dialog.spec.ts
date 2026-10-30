import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { account } from '../../../components/billing/billing.testing';
import { toIsoDate, startOfToday } from '../../../utils/dates';
import { PaymentDialog, PaymentDialogData } from './payment-dialog';

async function render(data: Partial<PaymentDialogData> = {}) {
  const save = vi.fn().mockReturnValue(of(account()));
  const close = vi.fn();
  await TestBed.configureTestingModule({
    imports: [PaymentDialog],
    providers: [
      { provide: MAT_DIALOG_DATA, useValue: { balance: 19000, save, ...data } },
      { provide: MatDialogRef, useValue: { close } },
    ],
  }).compileComponents();
  const fixture = TestBed.createComponent(PaymentDialog);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  const amount = el.querySelector<HTMLInputElement>('input[inputmode=decimal]')!;
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  const type = async (input: HTMLInputElement, value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  return { el, fixture, save, close, amount, submit, type };
}

describe('PaymentDialog', () => {
  it('suggests paying everything that is owed, today, in cash', async () => {
    const { amount, submit, save, close } = await render();

    expect(amount.value).toBe('19000');
    await submit();

    expect(save).toHaveBeenCalledWith({
      amount: 19000,
      method: 'Cash',
      paidOn: toIsoDate(startOfToday()),
      note: null,
    });
    expect(close).toHaveBeenCalledWith(account());
  });

  it('accepts a local amount with decimals and a note', async () => {
    const { el, amount, submit, save, type } = await render();
    await type(amount, '7.500,50');
    const note = [...el.querySelectorAll<HTMLInputElement>('input')].at(-1)!;
    await type(note, '  Comprobante 123 ');

    await submit();

    expect(save.mock.calls[0][0]).toMatchObject({ amount: 7500.5, note: 'Comprobante 123' });
  });

  it('does not let pay more than what is owed', async () => {
    const { el, amount, submit, save, type } = await render();
    await type(amount, '19000,01');

    await submit();

    expect(save).not.toHaveBeenCalled();
    expect(el.textContent).toContain('No puede superar lo que debe');
  });

  it('shows the API error and stays open', async () => {
    const { el, submit, close } = await render({
      save: vi.fn().mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 400,
              error: { status: 400, code: 'PaymentExceedsBalance' },
            }),
        ),
      ),
    });

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('.alert')?.textContent).toContain('El pago supera lo que se debe');
  });
});
