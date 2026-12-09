import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { StaffMember } from '../../../types/staff.type';
import { StaffDialog } from './staff-dialog';

const member: StaffMember = {
  userId: 'u1',
  firstName: 'Sofía',
  lastName: 'Gómez',
  email: 'sofia@parquesur.test',
  roles: ['Secretary'],
};

describe('StaffDialog', () => {
  let fixture: ComponentFixture<StaffDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(response = of(member)) {
    save = vi.fn().mockReturnValue(response);
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [StaffDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { save } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(StaffDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const typeEmail = async (value: string) => {
    const input = el.querySelector<HTMLInputElement>('input[type=email]')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const chooseRole = async (label: string) => {
    el.querySelector<HTMLElement>('mat-select .mat-mdc-select-trigger')!.click();
    await fixture.whenStable();
    [...document.querySelectorAll<HTMLElement>('mat-option')]
      .find((o) => o.textContent?.trim() === label)!
      .click();
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('gives the Secretary role by default and explains it', async () => {
    await render();
    expect(el.textContent).toContain('Afiliaciones, inscripciones, cuotas y pagos');
    await typeEmail('  sofia@parquesur.test ');

    await submit();

    expect(save).toHaveBeenCalledWith({ email: 'sofia@parquesur.test', role: 'Secretary' });
    expect(close).toHaveBeenCalledWith(member);
  });

  it('can give the Admin role', async () => {
    await render();
    await typeEmail('ana@parquesur.test');
    await chooseRole('Administrador');

    await submit();

    expect(save).toHaveBeenCalledWith({ email: 'ana@parquesur.test', role: 'Admin' });
  });

  it('validates the email before saving', async () => {
    await render();
    await typeEmail('no-es-email');

    await submit();

    expect(save).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Introduce un email válido');
  });

  it('shows the API error and stays open', async () => {
    await render(
      throwError(
        () => new HttpErrorResponse({ status: 404, error: { code: 'StaffUserNotFound' } }),
      ),
    );
    await typeEmail('nadie@parquesur.test');

    await submit();

    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'No hay ninguna cuenta con ese email.',
    );
    expect(close).not.toHaveBeenCalled();
  });
});
