import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CoachesService } from '../../services/coaches.service';
import { CoachDashboard as CoachDashboardData } from '../../types/coach.type';
import { CoachDashboard } from './coach-dashboard';

const dashboard: CoachDashboardData = {
  sports: [
    {
      sportId: 's1',
      sportName: 'Hockey sobre césped',
      activeCount: 7,
      pendingCount: 2,
      categories: [
        {
          categoryId: 'c1',
          name: 'Sub 14',
          gender: 'Female',
          minAge: 13,
          maxAge: 14,
          isActive: true,
          role: 'HeadCoach',
          from: '2026-03-01',
          activeCount: 5,
          pendingCount: 2,
        },
        {
          categoryId: 'c2',
          name: 'Sub 16',
          gender: 'Female',
          minAge: 15,
          maxAge: 16,
          isActive: false,
          role: 'Assistant',
          from: '2026-03-01',
          activeCount: 2,
          pendingCount: 0,
        },
      ],
    },
    {
      sportId: 's2',
      sportName: 'Básquet',
      activeCount: 1,
      pendingCount: 0,
      categories: [
        {
          categoryId: 'c3',
          name: 'Premini',
          gender: 'Mixed',
          minAge: null,
          maxAge: 10,
          isActive: true,
          role: 'HeadCoach',
          from: '2026-03-01',
          activeCount: 1,
          pendingCount: 0,
        },
      ],
    },
  ],
};

async function render(getMine: ReturnType<typeof vi.fn>) {
  await TestBed.configureTestingModule({
    imports: [CoachDashboard],
    providers: [provideRouter([]), { provide: CoachesService, useValue: { getMine } }],
  }).compileComponents();
  const fixture = TestBed.createComponent(CoachDashboard);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const text = (el: Element | null | undefined) => el?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

describe('CoachDashboard', () => {
  it('shows the totals of every category the coach trains', async () => {
    const el = await render(vi.fn().mockReturnValue(of(dashboard)));
    const cards = [...el.querySelectorAll('app-stat-card')].map(text);

    expect(cards[0]).toContain('Inscriptos activos');
    expect(cards[0]).toContain('8');
    expect(cards[0]).toContain('En 2 deportes');
    expect(cards[1]).toContain('2');
    expect(cards[2]).toContain('3');
  });

  it('shows each sport with its categories, enrollments, ages and role', async () => {
    const el = await render(vi.fn().mockReturnValue(of(dashboard)));
    const sections = [...el.querySelectorAll('section')];

    expect(sections.map((s) => text(s.querySelector('h2')))).toEqual([
      'Hockey sobre césped',
      'Básquet',
    ]);
    const [sub14, sub16] = [...sections[0].querySelectorAll('li')];
    expect(text(sub14.querySelector('.label'))).toBe('Sub 14 · Femenina');
    expect(text(sub14.querySelector('.value'))).toBe('5 inscriptos');
    expect(text(sub14.querySelector('.detail'))).toBe(
      'De 13 a 14 años · Principal · 2 pendientes de aprobar',
    );
    expect(text(sub16.querySelector('.detail'))).toBe('De 15 a 16 años · Ayudante · inactiva');
  });

  it('explains when the user does not coach any category', async () => {
    const el = await render(vi.fn().mockReturnValue(of({ sports: [] })));

    expect(el.textContent).toContain('No tienes categorías asignadas');
    expect(el.querySelector('app-stat-card')).toBeNull();
  });

  it('shows the error when the dashboard fails', async () => {
    const el = await render(vi.fn().mockReturnValue(throwError(() => new Error('boom'))));

    expect(el.querySelector('.alert')).not.toBeNull();
  });
});
