import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CommitteesService } from '../../services/committees.service';
import { SportEventsService } from '../../services/sport-events.service';
import { CommitteeDashboard as CommitteeDashboardData } from '../../types/committee.type';
import { CommitteeDashboard } from './committee-dashboard';

const dashboard: CommitteeDashboardData = {
  sports: [
    {
      sportId: 's1',
      sportName: 'Hockey',
      from: '2026-03-01',
      activeCount: 7,
      pendingCount: 2,
      categories: [
        {
          categoryId: 'c1',
          name: 'Sub 14',
          gender: 'Female',
          minAge: 13,
          maxAge: 14,
          activeCount: 5,
          pendingCount: 2,
        },
        {
          categoryId: 'c2',
          name: 'Primera',
          gender: 'Female',
          minAge: 18,
          maxAge: null,
          activeCount: 2,
          pendingCount: 0,
        },
      ],
    },
    {
      sportId: 's2',
      sportName: 'Básquet',
      from: '2026-03-01',
      activeCount: 0,
      pendingCount: 0,
      categories: [],
    },
  ],
};

async function render(getMine: ReturnType<typeof vi.fn>) {
  await TestBed.configureTestingModule({
    imports: [CommitteeDashboard],
    providers: [
      provideRouter([]),
      { provide: CommitteesService, useValue: { getMine } },
      { provide: SportEventsService, useValue: { getBySport: vi.fn(() => of([])) } },
    ],
  }).compileComponents();
  const fixture = TestBed.createComponent(CommitteeDashboard);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const text = (el: Element | null | undefined) => el?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

describe('CommitteeDashboard', () => {
  it('shows the totals of every category of its sports', async () => {
    const el = await render(vi.fn().mockReturnValue(of(dashboard)));
    const cards = [...el.querySelectorAll('app-stat-card')].map(text);

    expect(cards[0]).toContain('7');
    expect(cards[1]).toContain('2');
    expect(cards[2]).toContain('2');
  });

  it('lists each category linking to its roster, and says when a sport has none', async () => {
    const el = await render(vi.fn().mockReturnValue(of(dashboard)));
    const sections = [...el.querySelectorAll('section')];

    expect(sections.map((s) => text(s.querySelector('h2')))).toEqual(['Hockey', 'Básquet']);
    const [sub14] = [...sections[0].querySelectorAll('li')];
    expect(text(sub14.querySelector('.label'))).toBe('Sub 14 · Femenina');
    expect(text(sub14.querySelector('.detail'))).toBe('De 13 a 14 años · 2 pendientes de aprobar');
    expect(sub14.querySelector('a')?.getAttribute('href')).toBe('/coach/categories/c1');
    expect(text(sections[1])).toContain('Básquet no tiene categorías activas.');
  });

  it('explains when the user is not in any committee', async () => {
    const el = await render(vi.fn().mockReturnValue(of({ sports: [] })));

    expect(el.textContent).toContain('No integras la subcomisión de ningún deporte');
    expect(el.querySelector('app-stat-card')).toBeNull();
  });

  it('shows the error when the dashboard fails', async () => {
    const el = await render(vi.fn().mockReturnValue(throwError(() => new Error('boom'))));

    expect(el.querySelector('.alert')).not.toBeNull();
  });
});
