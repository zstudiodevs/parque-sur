import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { startOfToday, toIsoDate } from '../../../utils/dates';
import { FeeDialog, FeeDialogData } from './fee-dialog';

const fee = { id: 'f2', amount: 15000, validFrom: '2099-01-01' };

/** Primer día del mes que viene (`yyyy-MM-dd`), la fecha que propone el diálogo. */
const firstOfNextMonth = () => {
  const today = startOfToday();
  return toIsoDate(new Date(today.getFullYear(), today.getMonth() + 1, 1));
};

describe('FeeDialog', () => {
  let fixture: ComponentFixture<FeeDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(data: Partial<FeeDialogData> = {}) {
    save = vi.fn().mockReturnValue(of(fee));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [FeeDialog],
      providers: [
        {
          provide: MAT_DIALOG_DATA,
          useValue: { title: 'Nuevo arancel', amountHint: 'Lo paga cada inscripto', save, ...data },
        },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(FeeDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const inputs = () => el.querySelectorAll<HTMLInputElement>('input');
  const type = async (input: HTMLInputElement, value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('proposes the first day of next month and saves the amount', async () => {
    await render();
    expect(el.textContent).toContain('Nuevo arancel');
    expect(el.textContent).toContain('Lo paga cada inscripto');
    await type(inputs()[0], '15.000,50');

    await submit();

    expect(save).toHaveBeenCalledWith({ amount: 15000.5, validFrom: firstOfNextMonth() });
    expect(close).toHaveBeenCalledWith(fee);
  });

  it('validates the amount', async () => {
    await render();

    await submit();
    expect(el.textContent).toContain('Introduce el monto');

    await type(inputs()[0], 'mucho');
    expect(el.textContent).toContain('Introduce un monto válido');

    await type(inputs()[0], '10,555');
    expect(el.textContent).toContain('Máximo 2 decimales');
    expect(save).not.toHaveBeenCalled();
  });

  it('starts after the latest fee and does not accept earlier dates', async () => {
    await render({ latestValidFrom: '2099-01-01' });
    expect(inputs()[1].value).toBe('02/01/2099');
    expect(el.textContent).toContain('Después del 01/01/2099');
    await type(inputs()[0], '20000');
    await type(inputs()[1], '01/01/2099');

    await submit();

    expect(save).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Debe ser posterior al último cargado');
  });

  it('warns that a fee starting today cannot be removed', async () => {
    await render();
    const today = startOfToday().toLocaleDateString('es-AR', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
    });

    await type(inputs()[1], today);

    expect(el.textContent).toContain('Queda vigente desde ya y no se podrá quitar');
  });

  it('shows the API error and stays open', async () => {
    await render({
      save: vi.fn().mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 400,
              error: { status: 400, code: 'SportFeeValidFrom' },
            }),
        ),
      ),
    });
    await type(inputs()[0], '20000');

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'debe empezar después del último arancel',
    );
  });
});
