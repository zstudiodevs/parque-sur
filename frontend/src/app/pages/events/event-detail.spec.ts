import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { attendee, sportEvent } from '../../components/sport-event/sport-event.testing';
import { SportEventsService } from '../../services/sport-events.service';
import { SportsService } from '../../services/sports.service';
import { SportEvent } from '../../types/sport-event.type';
import { EventDetail } from './event-detail';

describe('EventDetail', () => {
  const future = new Date(Date.now() + 7 * 86_400_000).toISOString();

  async function render(result: SportEvent | HttpErrorResponse, dialogResult: unknown = undefined) {
    const service = {
      get: vi.fn(() =>
        result instanceof HttpErrorResponse ? throwError(() => result) : of(result),
      ),
      respond: vi.fn(() => of({ ...(result as SportEvent), goingCount: 1 })),
      cancel: vi.fn(() => of({ ...(result as SportEvent), status: 'Cancelled' })),
      update: vi.fn(),
    };
    const sports = {
      getSport: vi.fn(() =>
        of({
          categories: [
            { id: 'c1', name: 'Sub 14', isActive: true },
            { id: 'c2', name: 'Veteranas', isActive: false },
          ],
        }),
      ),
    };
    const dialog = { open: vi.fn(() => ({ afterClosed: () => of(dialogResult) })) };
    TestBed.configureTestingModule({
      imports: [EventDetail],
      providers: [
        provideRouter([]),
        { provide: SportEventsService, useValue: service },
        { provide: SportsService, useValue: sports },
        { provide: MatDialog, useValue: dialog },
        { provide: MatSnackBar, useValue: { open: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(EventDetail);
    fixture.componentRef.setInput('eventId', 'e1');
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, service, dialog };
  }

  it('shows the event and my answer, explaining that it is optional', async () => {
    const { element, service } = await render(
      sportEvent({
        startsAt: future,
        description: 'Traer vianda',
        attendees: [attendee({ isMine: true, canRespond: true })],
      }),
    );

    expect(service.get).toHaveBeenCalledWith('e1');
    expect(element.querySelector('h1')?.textContent).toContain('Torneo de verano');
    expect(element.textContent).toContain('Hockey · Todo el deporte');
    expect(element.textContent).toContain('Traer vianda');
    expect(element.textContent).toContain('se cuenta que no vas');
    expect(element.querySelector('.callups li')?.textContent).toContain('Sin responder');
    expect(element.textContent).not.toContain('Suspender');
  });

  it('lets answer', async () => {
    const { fixture, element, service } = await render(
      sportEvent({ startsAt: future, attendees: [attendee({ isMine: true, canRespond: true })] }),
    );

    element.querySelectorAll<HTMLButtonElement>('.callups .actions button')[1].click();
    await fixture.whenStable();

    expect(service.respond).toHaveBeenCalledWith('e1', 'p1', 'Declined');
  });

  it('shows the attendance to the manager, who can cancel it', async () => {
    const { fixture, element, service } = await render(
      sportEvent({
        startsAt: future,
        canManage: true,
        invitedCount: 2,
        goingCount: 1,
        notGoingCount: 1,
        noResponseCount: 1,
        attendees: [attendee({ response: 'Confirmed' }), attendee({ memberId: 'p2' })],
      }),
      true,
    );

    expect(element.textContent).toContain('2 invitados · 1 va · 1 no va (1 sin responder)');
    expect(element.querySelectorAll('.callups li').length).toBe(2);
    const cancel = [...element.querySelectorAll<HTMLButtonElement>('.header-actions button')].find(
      (b) => b.textContent?.includes('Suspender'),
    )!;
    cancel.click();
    await fixture.whenStable();

    expect(service.cancel).toHaveBeenCalledWith('e1');
    expect(element.textContent).toContain('Suspendido');
  });

  it('edits with the active categories of the sport', async () => {
    const { fixture, element, dialog } = await render(
      sportEvent({ startsAt: future, canManage: true }),
    );

    element.querySelector<HTMLButtonElement>('.header-actions button')!.click();
    await fixture.whenStable();

    const [, config] = dialog.open.mock.calls[0] as unknown as [
      unknown,
      { data: { categories: unknown } },
    ];
    expect(config.data.categories).toEqual([{ id: 'c1', name: 'Sub 14' }]);
  });

  it('shows why it cannot be seen', async () => {
    const { element } = await render(
      new HttpErrorResponse({ status: 403, error: { code: 'SportEventAccessDenied' } }),
    );

    expect(element.querySelector('.alert')?.textContent).toContain(
      'ni está dirigido a nadie de tu grupo',
    );
  });
});
