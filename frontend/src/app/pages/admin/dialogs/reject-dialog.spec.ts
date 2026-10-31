import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { RejectDialog, RejectDialogData } from './reject-dialog';

async function render(data: Partial<RejectDialogData<unknown>> = {}) {
  const save = vi.fn().mockReturnValue(of({ id: 'ms1' }));
  const close = vi.fn();
  await TestBed.configureTestingModule({
    imports: [RejectDialog],
    providers: [
      {
        provide: MAT_DIALOG_DATA,
        useValue: { title: 'Rechazar solicitud', hint: 'Lo verá el titular.', save, ...data },
      },
      { provide: MatDialogRef, useValue: { close } },
    ],
  }).compileComponents();
  const fixture = TestBed.createComponent(RejectDialog);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  const type = async (value: string) => {
    const textarea = el.querySelector('textarea')!;
    textarea.value = value;
    textarea.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  return { el, save, close, type, submit };
}

describe('RejectDialog', () => {
  it('shows the title, the hint and "Rechazar" by default', async () => {
    const { el } = await render();

    expect(el.textContent).toContain('Rechazar solicitud');
    expect(el.textContent).toContain('Lo verá el titular.');
    expect(el.querySelector('button[type=submit]')?.textContent?.trim()).toBe('Rechazar');
  });

  it('requires the reason', async () => {
    const { el, save, submit } = await render();

    await submit();

    expect(save).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Indica el motivo');
  });

  it('saves the trimmed reason and closes with the result', async () => {
    const { save, close, type, submit } = await render();
    await type('  Falta la documentación ');

    await submit();

    expect(save).toHaveBeenCalledWith('Falta la documentación');
    expect(close).toHaveBeenCalledWith({ id: 'ms1' });
  });

  it('uses the given action and length limit', async () => {
    const { el, save, type, submit } = await render({ action: 'Anular', maxLength: 10 });
    expect(el.querySelector('button[type=submit]')?.textContent?.trim()).toBe('Anular');
    await type('Un motivo largo');

    await submit();

    expect(save).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Máximo 10 caracteres');
  });

  it('shows the API error and stays open', async () => {
    const { el, close, type, submit } = await render({
      save: vi.fn().mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 400,
              error: { status: 400, code: 'ChargeHasPayments' },
            }),
        ),
      ),
    });
    await type('Error de carga');

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'La cuota tiene pagos aplicados',
    );
  });
});
