import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { By } from '@angular/platform-browser';
import { ExportButton } from '../../../components/export-button/export-button';
import { of, throwError } from 'rxjs';
import { match } from '../../../components/match/match.testing';
import { CoachesService } from '../../../services/coaches.service';
import { MatchesService } from '../../../services/matches.service';
import { TrainingsService } from '../../../services/trainings.service';
import { CoachRoster, RosterPlayer } from '../../../types/coach.type';
import { CategoryRoster, matchesPlayer, normalize } from './category-roster';

const player = (overrides: Partial<RosterPlayer> = {}): RosterPlayer => ({
  memberId: 'm1',
  enrollmentId: 'e1',
  memberNumber: 120,
  firstName: 'Ana',
  lastName: 'Álvarez',
  birthDate: '2000-01-01',
  sportAge: 26,
  gender: 'Female',
  status: 'Active',
  hasAccount: true,
  email: 'ana@parquesur.test',
  phoneNumber: '+5491123456789',
  guardian: null,
  ...overrides,
});

const roster = (players: RosterPlayer[]): CoachRoster => ({
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Sub 14',
  categoryGender: 'Female',
  minAge: 13,
  maxAge: 14,
  role: 'HeadCoach',
  sportAgeYear: 2026,
  activeCount: players.filter((p) => p.status === 'Active').length,
  pendingCount: players.filter((p) => p.status === 'Pending').length,
  players,
});

/** La descarga que el botón "Exportar a Excel" haría con los filtros actuales. */
function exportDownload(fixture: { debugElement: import('@angular/core').DebugElement }) {
  const button = fixture.debugElement.query(By.directive(ExportButton));
  return (button.componentInstance as ExportButton).download()();
}

describe('roster search helpers', () => {
  it('ignores accents and case', () => {
    expect(normalize('Lucía ÁLVAREZ')).toBe('lucia alvarez');
  });

  it('matches every term against name and member number', () => {
    expect(matchesPlayer(player(), 'ana alva')).toBe(true);
    expect(matchesPlayer(player(), '120')).toBe(true);
    expect(matchesPlayer(player(), 'lucia')).toBe(false);
  });
});

describe('CategoryRoster', () => {
  async function render(result: ReturnType<CoachesService['getMyRoster']>) {
    const getMyRoster = vi.fn(() => result);
    const exportMyRoster = vi.fn().mockReturnValue(of(new Blob()));
    TestBed.configureTestingModule({
      imports: [CategoryRoster],
      providers: [
        provideRouter([]),
        { provide: CoachesService, useValue: { getMyRoster, exportMyRoster } },
        { provide: MatchesService, useValue: { getByCategory: () => of([match()]) } },
        { provide: TrainingsService, useValue: { getByCategory: () => of([]) } },
      ],
    });
    const fixture = TestBed.createComponent(CategoryRoster);
    fixture.componentRef.setInput('categoryId', 'c1');
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, getMyRoster, exportMyRoster };
  }

  it('shows the category and each player with their contact', async () => {
    const { element, getMyRoster } = await render(of(roster([player()])));

    expect(getMyRoster).toHaveBeenCalledWith('c1');
    expect(element.querySelector('h1')?.textContent).toContain('Sub 14 · Femenina');
    expect(element.textContent).toContain('Principal');
    const row = element.querySelector('.players li') as HTMLElement;
    expect(row.textContent).toContain('Álvarez, Ana');
    expect(row.textContent).toContain('26 años');
    expect(row.textContent).toContain('+54 9 11 2345-6789');
    expect(row.querySelector('a[href="tel:+5491123456789"]')).not.toBeNull();
    expect(row.querySelector('a[href="https://wa.me/5491123456789"]')).not.toBeNull();
    expect(row.querySelector('a[href="mailto:ana@parquesur.test"]')).not.toBeNull();
  });

  it('shows the committee instead of a coach role and goes back to the committee panel', async () => {
    const { element } = await render(of({ ...roster([player()]), role: null }));

    expect(element.textContent).toContain('Subcomisión');
    expect(element.textContent).not.toContain('Principal');
    expect(element.querySelector('a.back')?.getAttribute('href')).toBe('/committee');
  });

  it('shows the guardian of minors and flags pending players', async () => {
    const minor = player({
      enrollmentId: 'e2',
      firstName: 'Lucía',
      lastName: 'Pérez',
      hasAccount: false,
      email: null,
      phoneNumber: null,
      status: 'Pending',
      guardian: {
        firstName: 'Marta',
        lastName: 'Gómez',
        email: 'marta@parquesur.test',
        phoneNumber: '+5491122223333',
      },
    });
    const { element } = await render(of(roster([minor])));
    const row = element.querySelector('.players li') as HTMLElement;

    expect(row.textContent).toContain('Pendiente de aprobar');
    expect(row.textContent).toContain('Sin cuenta');
    expect(row.textContent).toContain('Titular: Marta Gómez');
    expect(row.querySelector('a[href="https://wa.me/5491122223333"]')).not.toBeNull();
    expect(element.querySelector('.summary')?.textContent).toContain('1 pendiente de aprobar');
  });

  it('lists the upcoming matches of the category', async () => {
    const { element } = await render(of(roster([player()])));

    expect(element.querySelector('app-match-card')?.textContent).toContain(
      'Sub 14 vs Club Atlético',
    );
    expect(element.textContent).toContain('Nuevo partido');
  });

  it('explains an empty roster', async () => {
    const { element } = await render(of(roster([])));
    expect(element.textContent).toContain('Todavía no hay socios inscriptos');
  });

  it('filters by name when the roster is long', async () => {
    const players = Array.from({ length: 10 }, (_, i) =>
      player({ enrollmentId: `e${i}`, firstName: `Jugadora${i}`, memberNumber: 200 + i }),
    );
    const { fixture, element } = await render(of(roster(players)));
    const input = element.querySelector('input[type="search"]') as HTMLInputElement;

    input.value = 'jugadora3';
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    expect(element.querySelectorAll('.players li').length).toBe(1);
  });

  it('shows why a non-coach cannot see it', async () => {
    const forbidden = new HttpErrorResponse({
      status: 403,
      error: { status: 403, code: 'NotCoachOfCategory' },
    });
    const { element } = await render(throwError(() => forbidden));

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Solo quien entrena esta categoría o integra la subcomisión de su deporte puede ver su plantel.',
    );
  });

  it('exports the roster with the search applied', async () => {
    const { fixture, exportMyRoster } = await render(of(roster([player()])));
    (fixture.componentInstance as unknown as { search: { set(v: string): void } }).search.set(
      'ana',
    );

    exportDownload(fixture).subscribe();

    expect(exportMyRoster).toHaveBeenCalledWith('c1', 'ana');
  });

  it('does not offer the export without players', async () => {
    const { fixture } = await render(of(roster([])));

    expect(fixture.debugElement.query(By.directive(ExportButton))).toBeNull();
  });
});
