import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { TrainingSlot } from '../../types/training.type';
import { TrainingDialog, TrainingDialogData } from './training-dialog';

const slot: TrainingSlot = {
  id: 't1',
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Sub 14',
  categoryGender: 'Female',
  dayOfWeek: 'Thursday',
  startTime: '18:00:00',
  endTime: '19:30:00',
  location: 'Cancha 1',
  cancellations: [],
};

describe('TrainingDialog', () => {
  let fixture: ComponentFixture<TrainingDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(data: Partial<TrainingDialogData> = {}) {
    save = vi.fn().mockReturnValue(of(slot));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [TrainingDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { save, ...data } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(TrainingDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const inputs = () => el.querySelectorAll<HTMLInputElement>('input');
  const type = async (input: HTMLInputElement, value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const chooseDay = async (label: string) => {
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

  it('creates a weekly slot, on Tuesday by default', async () => {
    await render();
    expect(el.textContent).toContain('Nuevo horario');
    expect(el.querySelector('mat-select')?.textContent).toContain('Martes');
    await type(inputs()[0], '18:00');
    await type(inputs()[1], '19:30');

    await submit();

    expect(save).toHaveBeenCalledWith({
      dayOfWeek: 'Tuesday',
      startTime: '18:00:00',
      endTime: '19:30:00',
      location: null,
    });
    expect(close).toHaveBeenCalledWith(slot);
  });

  it('requires the times and that it ends after it starts', async () => {
    await render();

    await submit();
    expect(el.textContent).toContain('Indica la hora');

    await type(inputs()[0], '19:00');
    await type(inputs()[1], '18:30');
    await submit();
    expect(el.textContent).toContain('Tiene que ser después del inicio');
    expect(save).not.toHaveBeenCalled();
  });

  it('edits a slot with its current data', async () => {
    await render({ slot });
    expect(el.textContent).toContain('Editar horario');
    expect([...inputs()].map((i) => i.value)).toEqual(['18:00', '19:30', 'Cancha 1']);
    await chooseDay('Viernes');
    await type(inputs()[2], '  ');

    await submit();

    expect(save).toHaveBeenCalledWith({
      dayOfWeek: 'Friday',
      startTime: '18:00:00',
      endTime: '19:30:00',
      location: null,
    });
  });

  it('shows the API error and stays open', async () => {
    await render({ slot });
    save.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 404,
            error: { status: 404, code: 'TrainingSlotNotFound' },
          }),
      ),
    );

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'El horario de entrenamiento no existe.',
    );
  });
});
