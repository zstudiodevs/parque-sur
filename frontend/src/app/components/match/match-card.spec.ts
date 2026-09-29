import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Match } from '../../types/match.type';
import { CallupAnswer, MatchCard } from './match-card';
import { callup, match } from './match.testing';

describe('MatchCard', () => {
  async function render(value: Match) {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(MatchCard);
    fixture.componentRef.setInput('match', value);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('shows the match and links to its detail', async () => {
    const { element } = await render(match());

    expect(element.querySelector('.title')?.textContent).toContain('Sub 14 vs Club Atlético');
    expect(element.textContent).toContain('Sáb 3/10 · 15:00');
    expect(element.textContent).toContain('Local');
    expect(element.textContent).toContain('Presentación 14:00');
    expect(element.querySelector('a')?.getAttribute('href')).toBe('/matches/m1');
    // No es de nadie del grupo: no hay respuestas para mostrar
    expect(element.querySelector('.answer')).toBeNull();
  });

  it('lets answer for my called members and emits the answer', async () => {
    const value = match({
      callups: [
        callup({ isMine: true, canRespond: true }),
        callup({ memberId: 'p2', firstName: 'Ana' }),
      ],
    });
    const { fixture, element } = await render(value);
    const answers: CallupAnswer[] = [];
    fixture.componentInstance.respond.subscribe((a) => answers.push(a));

    expect(element.querySelectorAll('.answer').length).toBe(1);
    const buttons = element.querySelectorAll<HTMLButtonElement>('.answer button');
    buttons[0].click();

    expect(answers).toEqual([{ match: value, memberId: 'p1', response: 'Confirmed' }]);
  });

  it('keeps showing my answer once closed, without buttons', async () => {
    const { element } = await render(
      match({ status: 'Cancelled', callups: [callup({ isMine: true, response: 'Declined' })] }),
    );

    expect(element.textContent).toContain('Suspendido');
    expect(element.querySelector('.answer')?.textContent).toContain('No va');
    expect(element.querySelector('.answer button')).toBeNull();
  });

  it('shows the response summary to whoever manages it', async () => {
    const { element } = await render(
      match({ canManage: true, confirmedCount: 1, declinedCount: 0, pendingCount: 0 }),
    );

    expect(element.querySelector('.summary')?.textContent).toContain('1 citado');
    expect(element.querySelector('.summary')?.textContent).toContain('1 va');
  });
});
