import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of } from 'rxjs';
import { TrainingsService } from '../../services/trainings.service';
import { TrainingSlot } from '../../types/training.type';
import { toIsoDate } from '../../utils/dates';
import { CategoryTrainings } from './category-trainings';

describe('CategoryTrainings', () => {
  /** Hoy, para que haya un entrenamiento dentro de las próximas dos semanas. */
  const today = new Date();
  const days = [
    'Sunday',
    'Monday',
    'Tuesday',
    'Wednesday',
    'Thursday',
    'Friday',
    'Saturday',
  ] as const;

  const slot = (overrides: Partial<TrainingSlot> = {}): TrainingSlot => ({
    id: 's1',
    sportId: 'sp1',
    sportName: 'Hockey',
    categoryId: 'c1',
    categoryName: 'Sub 14',
    categoryGender: 'Female',
    dayOfWeek: days[today.getDay()],
    startTime: '18:00:00',
    endTime: '19:30:00',
    location: 'Cancha 2',
    cancellations: [],
    ...overrides,
  });

  async function render(slots: TrainingSlot[]) {
    const service = {
      getByCategory: vi.fn(() => of(slots)),
      restore: vi.fn(() => of(slots[0])),
    };
    TestBed.configureTestingModule({
      imports: [CategoryTrainings],
      providers: [
        { provide: TrainingsService, useValue: service },
        { provide: MatSnackBar, useValue: { open: vi.fn() } },
        { provide: MatDialog, useValue: { open: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(CategoryTrainings);
    fixture.componentRef.setInput('categoryId', 'c1');
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, service };
  }

  it('invites to create a schedule when there is none', async () => {
    const { element, service } = await render([]);

    expect(service.getByCategory).toHaveBeenCalledWith('c1');
    expect(element.textContent).toContain('No hay horarios de entrenamiento');
    expect(element.textContent).toContain('Nuevo horario');
  });

  it('lists the schedules and the next two weeks, today included', async () => {
    const { element } = await render([slot()]);

    expect(element.querySelector('.slots')?.textContent).toContain('de 18:00 a 19:30');
    expect(element.querySelector('.slots')?.textContent).toContain('Cancha 2');
    // Hoy y dentro de una semana
    expect(element.querySelectorAll('.days li').length).toBe(2);
    expect(element.querySelector('.days li')?.textContent).toContain('Suspender');
  });

  it('shows a cancelled day with its reason and restores it', async () => {
    const date = toIsoDate(today);
    const { fixture, element, service } = await render([
      slot({ cancellations: [{ date, reason: 'Lluvia' }] }),
    ]);
    const first = element.querySelector('.days li') as HTMLElement;

    expect(first.classList).toContain('cancelled');
    expect(first.textContent).toContain('Suspendido');
    expect(first.textContent).toContain('Lluvia');

    first.querySelector('button')!.click();
    await fixture.whenStable();
    expect(service.restore).toHaveBeenCalledWith('s1', date);
  });
});
