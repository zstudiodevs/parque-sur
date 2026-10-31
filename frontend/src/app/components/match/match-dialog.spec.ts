import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { toUtcIso } from '../../utils/match';
import { MatchDialog, MatchDialogData } from './match-dialog';
import { match } from './match.testing';

const players = [
  { memberId: 'p1', name: 'Juana Pérez' },
  { memberId: 'p2', name: 'Lucía Gómez' },
];

const day = new Date(2099, 2, 7);

describe('MatchDialog', () => {
  let fixture: ComponentFixture<MatchDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(data: Partial<MatchDialogData> = {}) {
    save = vi.fn().mockReturnValue(of(match()));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [MatchDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { save, ...data } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(MatchDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const inputs = () => el.querySelectorAll<HTMLInputElement>('input:not([type=checkbox])');
  const type = async (field: HTMLInputElement | HTMLTextAreaElement, value: string) => {
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  /** Rival, día, hora y presentación. */
  const fill = async (time = '15:00', meetTime = '14:00') => {
    const [opponent, date, start, meet] = inputs();
    await type(opponent, ' Club Atlético ');
    await type(date, '07/03/2099');
    await type(start, time);
    await type(meet, meetTime);
  };
  const click = async (element: HTMLElement) => {
    element.click();
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('creates a home match calling every player', async () => {
    await render({ players });
    expect(el.textContent).toContain('Nuevo partido');
    expect(el.textContent).toContain('Citados (2 de 2)');
    await fill();

    await submit();

    expect(save).toHaveBeenCalledWith(
      {
        startsAt: toUtcIso(day, '15:00'),
        meetAt: toUtcIso(day, '14:00'),
        opponent: 'Club Atlético',
        isHome: true,
        location: null,
        notes: null,
      },
      ['p1', 'p2'],
    );
    expect(close).toHaveBeenCalledWith(match());
  });

  it('lets choose away, the place, notes and who is called', async () => {
    await render({ players });
    await fill('10:30', '');
    await click(el.querySelectorAll<HTMLElement>('mat-button-toggle button')[1]);
    await type(inputs()[4], 'Club Atlético, cancha 2');
    await type(el.querySelector('textarea')!, 'Llevar camiseta alternativa');
    await click(el.querySelectorAll<HTMLInputElement>('mat-checkbox input')[0]);
    expect(el.textContent).toContain('Citados (1 de 2)');

    await submit();

    expect(save).toHaveBeenCalledWith(
      {
        startsAt: toUtcIso(day, '10:30'),
        meetAt: null,
        opponent: 'Club Atlético',
        isHome: false,
        location: 'Club Atlético, cancha 2',
        notes: 'Llevar camiseta alternativa',
      },
      ['p2'],
    );
  });

  it('calls all or none at once', async () => {
    await render({ players });
    const allOrNone = () => el.querySelector<HTMLButtonElement>('.players legend button')!;
    expect(allOrNone().textContent?.trim()).toBe('Ninguno');

    await click(allOrNone());

    expect(el.textContent).toContain('Citados (0 de 2)');
    expect(allOrNone().textContent?.trim()).toBe('Todos');
    await click(allOrNone());
    expect(el.textContent).toContain('Citados (2 de 2)');
  });

  it('says when the category has no players', async () => {
    await render({ players: [] });

    expect(el.textContent).toContain(
      'La categoría todavía no tiene jugadores con inscripción activa.',
    );
  });

  it('validates the required data and that the players meet before the match', async () => {
    await render({ players });

    await submit();
    expect(el.textContent).toContain('Escribe el rival');
    expect(el.textContent).toContain('Elige el día');
    expect(el.textContent).toContain('Indica la hora');

    await fill('15:00', '16:00');
    await submit();
    expect(el.textContent).toContain('Tiene que ser antes del partido');
    expect(save).not.toHaveBeenCalled();
  });

  it('edits a match with its current data and without the callup', async () => {
    const current = match({
      startsAt: toUtcIso(day, '15:00'),
      meetAt: toUtcIso(day, '14:00'),
      isHome: false,
      notes: 'Llevar agua',
    });
    await render({ match: current });

    expect(el.textContent).toContain('Editar partido');
    expect(el.querySelector('.players')).toBeNull();
    const [opponent, date, start, meet, location] = inputs();
    expect([opponent.value, date.value, start.value, meet.value, location.value]).toEqual([
      'Club Atlético',
      '07/03/2099',
      '15:00',
      '14:00',
      'Cancha 1',
    ]);
    await type(start, '16:00');

    await submit();

    expect(save).toHaveBeenCalledWith(
      {
        startsAt: toUtcIso(day, '16:00'),
        meetAt: toUtcIso(day, '14:00'),
        opponent: 'Club Atlético',
        isHome: false,
        location: 'Cancha 1',
        notes: 'Llevar agua',
      },
      [],
    );
  });

  it('shows the API error and stays open', async () => {
    await render({ players });
    save.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { status: 400, code: 'MatchAlreadyStarted' },
          }),
      ),
    );
    await fill();

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain('El partido ya empezó');
  });
});
