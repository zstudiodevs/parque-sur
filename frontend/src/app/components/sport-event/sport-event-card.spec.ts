import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SportEvent } from '../../types/sport-event.type';
import { SportEventAnswer, SportEventCard } from './sport-event-card';
import { attendee, sportEvent } from './sport-event.testing';

describe('SportEventCard', () => {
  async function render(value: SportEvent) {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(SportEventCard);
    fixture.componentRef.setInput('event', value);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('shows the event and links to its detail', async () => {
    const { element } = await render(sportEvent({ categories: [{ id: 'c1', name: 'Sub 14' }] }));

    expect(element.querySelector('.title')?.textContent).toContain('Torneo de verano');
    expect(element.textContent).toContain('Sáb 3/10 · 15:00');
    expect(element.textContent).toContain('Hockey · Sub 14');
    expect(element.textContent).toContain('Club Náutico');
    expect(element.querySelector('a')?.getAttribute('href')).toBe('/events/e1');
    expect(element.querySelector('.answer')).toBeNull();
    expect(element.querySelector('.summary')).toBeNull();
  });

  it('lets answer for my members and emits the answer', async () => {
    const value = sportEvent({
      attendees: [attendee({ isMine: true, canRespond: true }), attendee({ memberId: 'p2' })],
    });
    const { fixture, element } = await render(value);
    const answers: SportEventAnswer[] = [];
    fixture.componentInstance.respond.subscribe((a) => answers.push(a));

    expect(element.querySelectorAll('.answer').length).toBe(1);
    expect(element.querySelector('.answer')?.textContent).toContain('Sin responder');
    element.querySelectorAll<HTMLButtonElement>('.answer button')[1].click();

    expect(answers).toEqual([{ event: value, memberId: 'p1', response: 'Declined' }]);
  });

  it('shows the attendance to whoever manages it and the cancellation', async () => {
    const { element } = await render(
      sportEvent({ canManage: true, status: 'Cancelled', attendees: [attendee()] }),
    );

    expect(element.querySelector('.summary')?.textContent).toContain('1 invitado');
    expect(element.textContent).toContain('Suspendido');
  });
});
