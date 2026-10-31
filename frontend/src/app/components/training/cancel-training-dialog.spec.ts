import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { CancelTrainingDialog } from './cancel-training-dialog';

describe('CancelTrainingDialog', () => {
  let fixture: ComponentFixture<CancelTrainingDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    save = vi.fn().mockReturnValue(of({ id: 't1' }));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [CancelTrainingDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { when: 'Martes 29/9 de 18:00 a 19:30', save } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(CancelTrainingDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  const type = async (value: string) => {
    const input = el.querySelector('input')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const suspend = async () => {
    el.querySelector<HTMLButtonElement>('button.danger')!.click();
    await fixture.whenStable();
  };

  it('says which day is suspended and limits the reason', () => {
    expect(el.textContent).toContain('Martes 29/9 de 18:00 a 19:30. Se avisará a los jugadores.');
    expect(el.querySelector('input')?.getAttribute('maxlength')).toBe('200');
  });

  it('suspends with the trimmed reason', async () => {
    await type('  Lluvia ');

    await suspend();

    expect(save).toHaveBeenCalledWith('Lluvia');
    expect(close).toHaveBeenCalledWith({ id: 't1' });
  });

  it('suspends without a reason', async () => {
    await type('   ');

    await suspend();

    expect(save).toHaveBeenCalledWith(null);
  });

  it('shows the API error and stays open', async () => {
    save.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { status: 400, code: 'TrainingAlreadyCancelled' },
          }),
      ),
    );

    await suspend();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'Ese entrenamiento ya está suspendido.',
    );
  });
});
