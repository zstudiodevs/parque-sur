import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { callup, match } from '../../components/match/match.testing';
import { CoachesService } from '../../services/coaches.service';
import { MatchesService } from '../../services/matches.service';
import { Match } from '../../types/match.type';
import { MatchDetail } from './match-detail';

describe('MatchDetail', () => {
  const future = new Date(Date.now() + 7 * 86_400_000).toISOString();

  async function render(result: Match | HttpErrorResponse) {
    const service = {
      get: vi.fn(() =>
        result instanceof HttpErrorResponse ? throwError(() => result) : of(result),
      ),
      respond: vi.fn(() => of({ ...(result as Match), confirmedCount: 1 })),
    };
    TestBed.configureTestingModule({
      imports: [MatchDetail],
      providers: [
        provideRouter([]),
        { provide: MatchesService, useValue: service },
        { provide: CoachesService, useValue: {} },
        { provide: MatSnackBar, useValue: { open: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(MatchDetail);
    fixture.componentRef.setInput('matchId', 'm1');
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, service };
  }

  it('shows the match with its called players and their answers', async () => {
    const { element, service } = await render(
      match({
        startsAt: future,
        notes: 'Traer camiseta alternativa',
        callups: [
          callup({ response: 'Declined', note: 'Viaja' }),
          callup({ memberId: 'p2', lastName: 'Álvarez', firstName: 'Ana' }),
        ],
      }),
    );

    expect(service.get).toHaveBeenCalledWith('m1');
    expect(element.querySelector('h1')?.textContent).toContain('vs Club Atlético');
    expect(element.textContent).toContain('Traer camiseta alternativa');
    const rows = element.querySelectorAll('.callups li');
    expect(rows.length).toBe(2);
    expect(rows[0].textContent).toContain('No va');
    expect(rows[0].textContent).toContain('Viaja');
    // No gestiona el partido: no hay acciones de entrenador
    expect(element.textContent).not.toContain('Suspender');
  });

  it('lets the player answer', async () => {
    const { fixture, element, service } = await render(
      match({ startsAt: future, callups: [callup({ isMine: true, canRespond: true })] }),
    );

    element.querySelector<HTMLButtonElement>('.callups .actions button')!.click();
    await fixture.whenStable();

    expect(service.respond).toHaveBeenCalledWith('m1', 'p1', 'Confirmed');
  });

  it('offers the coach actions while open', async () => {
    const { element } = await render(match({ startsAt: future, canManage: true }));

    expect(element.textContent).toContain('Editar');
    expect(element.textContent).toContain('Citación');
    expect(element.textContent).toContain('Suspender');
  });

  it('explains when the user cannot see it', async () => {
    const { element } = await render(
      new HttpErrorResponse({ status: 403, error: { status: 403, code: 'MatchAccessDenied' } }),
    );

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'no es de una categoría tuya',
    );
  });
});
