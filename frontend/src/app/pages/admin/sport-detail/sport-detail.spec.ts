import { signal } from '@angular/core';
import { SportEventsService } from '../../../services/sport-events.service';
import { AuthStore } from '../../../stores/auth.store';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CoachesService } from '../../../services/coaches.service';
import { CommitteesService } from '../../../services/committees.service';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { SportsService } from '../../../services/sports.service';
import { CoachAssignment } from '../../../types/coach.type';
import { Sport } from '../../../types/sport.type';
import { CoachDialogData } from '../dialogs/coach-dialog';
import { CommitteeDialogData } from '../dialogs/committee-dialog';
import { FeeDialogData } from '../dialogs/fee-dialog';
import { SportDetail } from './sport-detail';

const sport = (overrides: Partial<Sport> = {}): Sport => ({
  id: 's1',
  name: 'Hockey',
  isActive: true,
  currentFee: { id: 'f1', amount: 15000, validFrom: '2026-01-01' },
  categories: [
    { id: 'c1', name: 'Sub 14', gender: 'Female', minAge: 13, maxAge: 14, isActive: true },
    { id: 'c2', name: 'Primera', gender: 'Female', minAge: 18, maxAge: null, isActive: false },
    { id: 'c3', name: 'Mini', gender: 'Mixed', minAge: null, maxAge: 8, isActive: true },
  ],
  ...overrides,
});

const coach = (overrides: Partial<CoachAssignment> = {}): CoachAssignment => ({
  id: 'a1',
  memberId: 'm1',
  userId: 'u1',
  firstName: 'Pablo',
  lastName: 'Díaz',
  email: 'pablo@parquesur.test',
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Sub 14',
  categoryGender: 'Female',
  role: 'HeadCoach',
  from: '2026-03-01',
  to: null,
  isCurrent: true,
  ...overrides,
});

const coaches = [
  coach(),
  coach({ id: 'a2', firstName: 'Laura', lastName: 'Ruiz', role: 'Assistant', isCurrent: false }),
];

describe('SportDetail', () => {
  let fixture: ComponentFixture<SportDetail>;
  let el: HTMLElement;
  let sports: Record<
    'getSport' | 'getFees' | 'setSportActive' | 'setCategoryActive' | 'addFee' | 'removeFee',
    ReturnType<typeof vi.fn>
  >;
  let coachesService: Record<'search' | 'assign' | 'end', ReturnType<typeof vi.fn>>;
  let committeesService: Record<'search' | 'assign' | 'end', ReturnType<typeof vi.fn>>;
  let dialog: { open: ReturnType<typeof vi.fn> };
  let snackBar: { open: ReturnType<typeof vi.fn> };
  const isAdmin = signal(false);

  const dialogsReturn = (...results: unknown[]) => {
    for (const result of results) {
      dialog.open.mockReturnValueOnce({ afterClosed: () => of(result) });
    }
  };
  const button = (label: string, root: ParentNode = el) =>
    [...root.querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes(label),
    )!;
  const openMenu = async (category: string) => {
    el.querySelector<HTMLButtonElement>(`[aria-label="Acciones de ${category}"]`)!.click();
    await fixture.whenStable();
    return document.querySelector('.mat-mdc-menu-panel')!;
  };

  async function render(current = sport()) {
    sports = {
      getSport: vi.fn().mockReturnValue(of(current)),
      getFees: vi.fn().mockReturnValue(of([{ id: 'f2', amount: 18000, validFrom: '2099-01-01' }])),
      setSportActive: vi.fn(),
      setCategoryActive: vi.fn().mockReturnValue(of({})),
      addFee: vi.fn(),
      removeFee: vi.fn().mockReturnValue(of(undefined)),
    };
    coachesService = {
      search: vi.fn().mockReturnValue(of(coaches)),
      assign: vi.fn(),
      end: vi.fn().mockReturnValue(of(undefined)),
    };
    committeesService = {
      search: vi.fn().mockReturnValue(
        of([
          {
            id: 'k1',
            memberId: 'm9',
            userId: 'u9',
            firstName: 'Pedro',
            lastName: 'Gómez',
            email: 'pedro@parquesur.test',
            sportId: 's1',
            sportName: 'Hockey',
            from: '2026-03-01',
            to: null,
            isCurrent: true,
          },
        ]),
      ),
      assign: vi.fn(),
      end: vi.fn().mockReturnValue(of(undefined)),
    };
    dialog = { open: vi.fn() };
    snackBar = { open: vi.fn() };
    isAdmin.set(false);
    await TestBed.configureTestingModule({
      imports: [SportDetail],
      providers: [
        provideRouter([]),
        { provide: SportsService, useValue: sports },
        {
          provide: EnrollmentsService,
          useValue: {
            counts: () => of([{ categoryId: 'c1', activeCount: 12, pendingCount: 2 }]),
          },
        },
        { provide: CoachesService, useValue: coachesService },
        { provide: CommitteesService, useValue: committeesService },
        { provide: SportEventsService, useValue: { getBySport: vi.fn(() => of([])) } },
        { provide: AuthStore, useValue: { isAdmin } },
        { provide: MatDialog, useValue: dialog },
        { provide: MatSnackBar, useValue: snackBar },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(SportDetail);
    fixture.componentRef.setInput('id', 's1');
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  it('groups the categories by gender with their ages, players and coaches', async () => {
    await render();

    const groups = [...el.querySelectorAll('.groups .group')].map((g) => ({
      title: g.querySelector('h3')?.textContent,
      rows: [...g.querySelectorAll('li')].map((li) => li.textContent!.replace(/\s+/g, ' ').trim()),
    }));

    expect(groups.map((g) => g.title)).toEqual(['Femeninas', 'Mixtas']);
    expect(groups[0].rows[0]).toContain('De 13 a 14 años · 12 inscriptos · 2 por aprobar');
    expect(groups[0].rows[0]).toContain('Pablo Díaz · Laura Ruiz (ayudante)');
    expect(groups[0].rows[1]).toContain('Inactiva');
    expect(groups[1].rows[0]).toContain('Hasta 8 años');
  });

  it('lists the coaches, marking the scheduled ones', async () => {
    await render();

    const rows = [...el.querySelectorAll('[aria-labelledby=coaches-title] li')].map((li) =>
      li.textContent!.replace(/\s+/g, ' ').trim(),
    );
    expect(rows[0]).toContain('Sub 14 · Principal · desde el 01/03/2026');
    expect(rows[1]).toContain('Programado');
  });

  it('asks before deactivating the sport', async () => {
    await render();
    sports.setSportActive.mockReturnValue(of(sport({ isActive: false })));
    dialogsReturn(true);

    button('Desactivar').click();
    await fixture.whenStable();

    expect(sports.setSportActive).toHaveBeenCalledWith('s1', false);
    expect(snackBar.open).toHaveBeenCalledWith('Deporte desactivado', undefined, {
      duration: 3000,
    });
    expect(el.querySelector('.title')?.textContent).toContain('Inactivo');
    expect(button('Asignar entrenador')).toBeUndefined();
  });

  it('shows the renamed sport', async () => {
    await render();
    dialogsReturn(sport({ name: 'Hockey sobre césped' }));

    button('Renombrar').click();
    await fixture.whenStable();

    expect(el.querySelector('h1')?.textContent).toBe('Hockey sobre césped');
  });

  it('reloads after creating a category', async () => {
    await render();
    dialogsReturn({ id: 'c4' });

    button('Nueva categoría').click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1]).toEqual({ data: { sportId: 's1', category: undefined } });
    expect(sports.getSport).toHaveBeenCalledTimes(2);
    expect(snackBar.open).toHaveBeenCalledWith('Categoría creada', undefined, { duration: 3000 });
  });

  it('activates a category from its menu', async () => {
    await render();
    const menu = await openMenu('Primera');

    expect(button('Asignar entrenador', menu)).toBeUndefined();
    button('Activar', menu).click();
    await fixture.whenStable();

    expect(sports.setCategoryActive).toHaveBeenCalledWith('s1', 'c2', true);
    expect(snackBar.open).toHaveBeenCalledWith('Categoría activada', undefined, { duration: 3000 });
  });

  it('assigns a coach to a category among the active ones', async () => {
    await render();
    dialogsReturn(coach({ id: 'a3' }));
    const menu = await openMenu('Sub 14');

    button('Asignar entrenador', menu).click();
    await fixture.whenStable();

    const data = dialog.open.mock.calls[0][1].data as CoachDialogData;
    expect(data.categoryId).toBe('c1');
    expect(data.categories.map((c) => c.id)).toEqual(['c1', 'c3']);
    const request = {
      email: 'x@y.z',
      categoryId: 'c1',
      role: 'HeadCoach' as const,
      from: '2026-11-01',
    };
    data.save(request);
    expect(coachesService.assign).toHaveBeenCalledWith(request);
    expect(coachesService.search).toHaveBeenCalledTimes(2);
    expect(snackBar.open).toHaveBeenCalledWith('Entrenador asignado', undefined, {
      duration: 3000,
    });
  });

  it('removes a coach after confirming', async () => {
    await render();
    dialogsReturn(true);

    el.querySelector<HTMLButtonElement>('[aria-label="Quitar a Laura Ruiz"]')!.click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1].data.message).toContain('la asignación se borra');
    expect(coachesService.end).toHaveBeenCalledWith('a2');
    expect(snackBar.open).toHaveBeenCalledWith('Entrenador quitado', undefined, { duration: 3000 });
  });

  it('lists the sport committee and adds a member to it', async () => {
    await render();
    const rows = [...el.querySelectorAll('[aria-labelledby=committee-title] li')];
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('Pedro Gómez');
    expect(rows[0].textContent).toContain('Desde el 01/03/2026');
    dialogsReturn({ id: 'k2' });

    button('Agregar integrante').click();
    await fixture.whenStable();

    const data = dialog.open.mock.calls[0][1].data as CommitteeDialogData;
    expect(data.sportId).toBe('s1');
    const request = { email: 'x@y.z', sportId: 's1', from: '2026-11-01' };
    data.save(request);
    expect(committeesService.assign).toHaveBeenCalledWith(request);
    expect(committeesService.search).toHaveBeenCalledTimes(2);
    expect(snackBar.open).toHaveBeenCalledWith('Integrante agregado a la subcomisión', undefined, {
      duration: 3000,
    });
  });

  it('removes a committee member after confirming', async () => {
    await render();
    dialogsReturn(true);

    el.querySelector<HTMLButtonElement>('[aria-label="Quitar a Pedro Gómez"]')!.click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1].data.message).toContain('Queda en el historial');
    expect(committeesService.end).toHaveBeenCalledWith('k1');
  });

  it('adds a fee after the latest one', async () => {
    await render();
    dialogsReturn({ id: 'f3' });

    button('Nuevo arancel').click();
    await fixture.whenStable();

    const data = dialog.open.mock.calls[0][1].data as FeeDialogData;
    expect(data.latestValidFrom).toBe('2099-01-01');
    data.save({ amount: 20000, validFrom: '2099-02-01' });
    expect(sports.addFee).toHaveBeenCalledWith('s1', { amount: 20000, validFrom: '2099-02-01' });
    expect(sports.getFees).toHaveBeenCalledTimes(2);
    expect(snackBar.open).toHaveBeenCalledWith('Arancel creado', undefined, { duration: 3000 });
  });

  it('removes a scheduled fee after confirming', async () => {
    await render();
    dialogsReturn(true);

    el.querySelector<HTMLButtonElement>('[aria-label="Quitar monto programado"]')!.click();
    await fixture.whenStable();

    expect(sports.removeFee).toHaveBeenCalledWith('s1', 'f2');
    expect(snackBar.open).toHaveBeenCalledWith('Arancel quitado', undefined, { duration: 3000 });
  });

  it('shows action errors', async () => {
    await render();
    sports.setCategoryActive.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 404, error: { status: 404 } })),
    );
    const menu = await openMenu('Sub 14');

    button('Desactivar', menu).click();

    expect(snackBar.open).toHaveBeenCalledWith(expect.any(String), 'Cerrar', { duration: 6000 });
  });

  it('explains what to do without categories', async () => {
    await render(sport({ categories: [] }));

    expect(el.textContent).toContain('Todavía no hay categorías.');
  });

  it('shows the events of the sport only to the Admin', async () => {
    await render();
    expect(el.querySelector('app-sport-events')).toBeNull();

    isAdmin.set(true);
    await fixture.whenStable();

    expect(el.querySelector('app-sport-events')?.textContent).toContain('Nuevo evento');
  });
});
