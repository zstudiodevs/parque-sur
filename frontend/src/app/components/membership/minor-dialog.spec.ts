import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { toIsoDate } from '../../utils/dates';
import { MinorDialog } from './minor-dialog';

describe('MinorDialog', () => {
  let fixture: ComponentFixture<MinorDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let dialogRef: { close: ReturnType<typeof vi.fn> };

  const setInput = (index: number, value: string) => {
    const input = el.querySelectorAll<HTMLInputElement>('input')[index];
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };
  const selectGender = (label: string) => {
    el.querySelector<HTMLElement>('mat-select .mat-mdc-select-trigger')!.click();
    fixture.detectChanges();
    [...document.querySelectorAll<HTMLElement>('mat-option')]
      .find((o) => o.textContent?.trim() === label)!
      .click();
    fixture.detectChanges();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    fixture.detectChanges();
  };
  /** Fecha dd/mm/aaaa de hace `years` años. */
  const yearsAgo = (years: number) => {
    const date = new Date();
    date.setFullYear(date.getFullYear() - years);
    return date.toLocaleDateString('es-AR', { day: '2-digit', month: '2-digit', year: 'numeric' });
  };
  const isoYearsAgo = (years: number) => {
    const date = new Date();
    date.setFullYear(date.getFullYear() - years);
    return toIsoDate(date);
  };

  beforeEach(async () => {
    save = vi.fn();
    dialogRef = { close: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [MinorDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { save } },
        { provide: MatDialogRef, useValue: dialogRef },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(MinorDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  it('only accepts children younger than 15', async () => {
    setInput(0, 'Sol');
    setInput(1, 'Pérez');
    setInput(2, yearsAgo(15));
    selectGender('Femenino');
    await submit();

    expect(el.textContent).toContain('Debe ser menor de 15');
    expect(save).not.toHaveBeenCalled();
  });

  it('saves the minor and closes with the updated membership', async () => {
    const membership = { id: 'ms1' };
    save.mockReturnValue(of(membership));

    setInput(0, ' Sol ');
    setInput(1, 'Pérez');
    setInput(2, yearsAgo(8));
    selectGender('Femenino');
    await submit();

    expect(save).toHaveBeenCalledWith({
      firstName: 'Sol',
      lastName: 'Pérez',
      birthDate: isoYearsAgo(8),
      gender: 'Female',
    });
    expect(dialogRef.close).toHaveBeenCalledWith(membership);
  });

  it('shows API errors translated', async () => {
    save.mockReturnValue(
      throwError(
        () => new HttpErrorResponse({ status: 400, error: { code: 'MinorRequiresFamilyPlan' } }),
      ),
    );
    setInput(0, 'Sol');
    setInput(1, 'Pérez');
    setInput(2, yearsAgo(8));
    selectGender('Femenino');
    await submit();

    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'solo pueden sumarse a un grupo familiar',
    );
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
