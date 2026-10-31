import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { CallupsDialog } from './callups-dialog';
import { match } from './match.testing';

const players = [
  { memberId: 'p1', name: 'Juana Pérez' },
  { memberId: 'p2', name: 'Lucía Gómez' },
  { memberId: 'p3', name: 'Sol Díaz' },
];

describe('CallupsDialog', () => {
  let fixture: ComponentFixture<CallupsDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    save = vi.fn().mockReturnValue(of(match()));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [CallupsDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { players, selected: ['p1', 'p2'], save } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(CallupsDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  const checkboxes = () => el.querySelectorAll<HTMLInputElement>('mat-checkbox input');
  const saveButton = () =>
    [...el.querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes('Guardar citación'),
    )!;

  it('starts with the current callup checked', () => {
    expect([...checkboxes()].map((c) => c.checked)).toEqual([true, true, false]);
    expect(el.textContent).toContain('2 de 3 citados');
  });

  it('saves the new callup', async () => {
    checkboxes()[0].click();
    checkboxes()[2].click();
    await fixture.whenStable();
    expect(el.textContent).toContain('2 de 3 citados');

    saveButton().click();
    await fixture.whenStable();

    expect(save).toHaveBeenCalledWith(['p2', 'p3']);
    expect(close).toHaveBeenCalledWith(match());
  });

  it('shows the API error and stays open', async () => {
    save.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { status: 400, code: 'MatchAlreadyStarted' },
          }),
      ),
    );

    saveButton().click();
    await fixture.whenStable();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain('El partido ya empezó');
    expect(saveButton().disabled).toBe(false);
  });
});
