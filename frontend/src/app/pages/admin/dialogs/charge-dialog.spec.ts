import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { account } from '../../../components/billing/billing.testing';
import { formatBillingMonth, toBillingMonth } from '../../../utils/billing';
import { startOfToday } from '../../../utils/dates';
import { ChargeDialog } from './charge-dialog';

/** `yyyy-MM` de hace `back` meses. */
const month = (back: number) => {
  const today = startOfToday();
  return toBillingMonth(new Date(today.getFullYear(), today.getMonth() - back, 1));
};

describe('ChargeDialog', () => {
  let fixture: ComponentFixture<ChargeDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(existingMonths: string[]) {
    save = vi.fn().mockReturnValue(of(account()));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [ChargeDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { existingMonths, save } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(ChargeDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  const options = async () => {
    el.querySelector<HTMLElement>('mat-select .mat-mdc-select-trigger')!.click();
    await fixture.whenStable();
    return [...document.querySelectorAll<HTMLElement>('mat-option')];
  };

  it('offers the last 12 months without a charge, the most recent first', async () => {
    await render([month(0), month(2)]);

    const labels = (await options()).map((o) => o.textContent?.trim());

    expect(labels).toHaveLength(10);
    expect(labels[0]).toBe(formatBillingMonth(month(1)));
    expect(labels).not.toContain(formatBillingMonth(month(2)));
    expect(labels.at(-1)).toBe(formatBillingMonth(month(11)));
  });

  it('generates the most recent month by default', async () => {
    await render([]);

    await submit();

    expect(save).toHaveBeenCalledWith(month(0));
    expect(close).toHaveBeenCalledWith(account());
  });

  it('generates the chosen month', async () => {
    await render([]);

    (await options())[3].click();
    await fixture.whenStable();
    await submit();

    expect(save).toHaveBeenCalledWith(month(3));
  });

  it('says when every recent month already has its charge', async () => {
    await render(Array.from({ length: 12 }, (_, i) => month(i)));

    expect(el.textContent).toContain('Ya tiene la cuota de todos los meses recientes.');
    expect(el.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(true);
  });

  it('shows the API error and stays open', async () => {
    await render([]);
    save.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { status: 409, code: 'ChargeAlreadyExists' },
          }),
      ),
    );

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'La afiliación ya tiene la cuota de ese mes.',
    );
  });
});
