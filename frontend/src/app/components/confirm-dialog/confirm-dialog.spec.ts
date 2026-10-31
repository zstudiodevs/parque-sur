import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { confirm } from './confirm-dialog';

describe('confirm', () => {
  let dialog: MatDialog;

  const open = (danger?: boolean) => {
    const result = firstValueFrom(
      confirm(dialog, {
        title: 'Cancelar afiliación',
        message: 'Los socios dejan de serlo.',
        confirmLabel: 'Cancelar afiliación',
        danger,
      }),
    );
    TestBed.tick();
    const buttons = [...document.querySelectorAll<HTMLButtonElement>('mat-dialog-actions button')];
    return { result, cancel: buttons[0], accept: buttons[1] };
  };

  beforeEach(() => {
    TestBed.configureTestingModule({});
    dialog = TestBed.inject(MatDialog);
  });

  afterEach(() => dialog.closeAll());

  it('shows the title, the message and the confirm label', () => {
    const { accept } = open();

    expect(document.querySelector('[mat-dialog-title]')?.textContent).toContain(
      'Cancelar afiliación',
    );
    expect(document.querySelector('mat-dialog-content')?.textContent).toContain(
      'Los socios dejan de serlo.',
    );
    expect(accept.textContent?.trim()).toBe('Cancelar afiliación');
    expect(accept.classList).not.toContain('danger');
  });

  it('emits true when confirmed', async () => {
    const { result, accept } = open(true);

    expect(accept.classList).toContain('danger');
    accept.click();

    expect(await result).toBe(true);
  });

  it('emits false when cancelled or dismissed', async () => {
    const first = open();
    first.cancel.click();
    expect(await first.result).toBe(false);

    const second = open();
    dialog.closeAll();
    expect(await second.result).toBe(false);
  });
});
