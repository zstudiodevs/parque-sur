import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { toUtcIso } from '../../utils/match';
import { SportEventDialog, SportEventDialogData } from './sport-event-dialog';
import { sportEvent } from './sport-event.testing';

const categories = [
  { id: 'c1', name: 'Sub 14' },
  { id: 'c2', name: 'Primera' },
];

const day = new Date(2099, 2, 7);

describe('SportEventDialog', () => {
  let fixture: ComponentFixture<SportEventDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(data: Partial<SportEventDialogData> = {}) {
    save = vi.fn().mockReturnValue(of(sportEvent()));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [SportEventDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { save, categories, ...data } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(SportEventDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const inputs = () => el.querySelectorAll<HTMLInputElement>('input:not([type=checkbox])');
  const checkboxes = () => el.querySelectorAll<HTMLInputElement>('input[type=checkbox]');
  const type = async (field: HTMLInputElement | HTMLTextAreaElement, value: string) => {
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  /** Nombre, día y hora. */
  const fill = async () => {
    const [title, date, start] = inputs();
    await type(title, ' Torneo de verano ');
    await type(date, '07/03/2099');
    await type(start, '15:00');
  };
  const click = async (element: HTMLElement) => {
    element.click();
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('creates an event for the whole sport', async () => {
    await render();
    expect(el.textContent).toContain('Nuevo evento');
    await fill();

    await submit();

    expect(save).toHaveBeenCalledWith({
      categoryIds: [],
      title: 'Torneo de verano',
      description: null,
      startsAt: toUtcIso(day, '15:00'),
      endsAt: null,
      location: null,
    });
    expect(close).toHaveBeenCalledWith(sportEvent());
  });

  it('creates an event for some categories, ending another day', async () => {
    await render();
    await fill();
    await type(inputs()[3], '08/03/2099');
    await type(inputs()[4], '13:00');
    await click(checkboxes()[0]);
    await click(checkboxes()[2]);

    await submit();

    expect(save).toHaveBeenCalledWith(
      expect.objectContaining({
        categoryIds: ['c2'],
        endsAt: toUtcIso(new Date(2099, 2, 8), '13:00'),
      }),
    );
  });

  it('asks for a category when the whole sport is unchecked', async () => {
    await render();
    await fill();
    await click(checkboxes()[0]);

    await submit();

    expect(save).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Elige al menos una categoría');
  });

  it('rejects an end before the start', async () => {
    await render();
    await fill();
    await type(inputs()[4], '14:00');

    await submit();

    expect(save).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Tiene que ser después del inicio');
  });

  it('edits an event keeping its categories and shows API errors', async () => {
    const existing = sportEvent({
      categories: [{ id: 'c1', name: 'Sub 14' }],
      startsAt: new Date(2099, 2, 7, 15, 0).toISOString(),
      endsAt: new Date(2099, 2, 7, 19, 0).toISOString(),
    });
    await render({ event: existing });
    save.mockReturnValue(
      throwError(
        () => new HttpErrorResponse({ status: 400, error: { code: 'SportEventCancelled' } }),
      ),
    );
    expect(el.textContent).toContain('Editar evento');
    expect(inputs()[0].value).toBe('Torneo de verano');

    await submit();

    expect(save).toHaveBeenCalledWith(
      expect.objectContaining({ categoryIds: ['c1'], endsAt: toUtcIso(day, '19:00') }),
    );
    expect(el.textContent).toContain('El evento está suspendido.');
    expect(close).not.toHaveBeenCalled();
  });
});
