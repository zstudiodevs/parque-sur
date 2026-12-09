import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { SportEventsService } from '../../services/sport-events.service';
import { SportEvent } from '../../types/sport-event.type';
import { SportEventsSection } from './sport-events-section';
import { sportEvent } from './sport-event.testing';

describe('SportEventsSection', () => {
  const categories = [{ id: 'c1', name: 'Sub 14' }];

  async function render(events: SportEvent[], created: SportEvent | undefined = undefined) {
    const service = {
      getBySport: vi.fn(() => of(events)),
      create: vi.fn(() => of(created)),
      respond: vi.fn(),
    };
    const dialog = { open: vi.fn(() => ({ afterClosed: () => of(created) })) };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: SportEventsService, useValue: service },
        { provide: MatDialog, useValue: dialog },
        { provide: MatSnackBar, useValue: { open: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(SportEventsSection);
    fixture.componentRef.setInput('sportId', 's1');
    fixture.componentRef.setInput('categories', categories);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, service, dialog };
  }

  it('lists the upcoming events of the sport', async () => {
    const { element, service } = await render([sportEvent(), sportEvent({ id: 'e2' })]);

    expect(service.getBySport).toHaveBeenCalledWith('s1');
    expect(element.querySelectorAll('app-sport-event-card')).toHaveLength(2);
  });

  it('explains when there are none', async () => {
    const { element } = await render([]);

    expect(element.textContent).toContain('No hay eventos por delante');
  });

  it('creates an event for the sport and opens it', async () => {
    const { fixture, element, service, dialog } = await render([], sportEvent({ id: 'e9' }));
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    element.querySelector<HTMLButtonElement>('.section-header button')!.click();
    await fixture.whenStable();

    const [, config] = dialog.open.mock.calls[0] as unknown as [
      unknown,
      { data: { categories: unknown; save: (d: object) => unknown } },
    ];
    expect(config.data.categories).toEqual(categories);
    config.data.save({ title: 'Torneo' });
    expect(service.create).toHaveBeenCalledWith({ title: 'Torneo', sportId: 's1' });
    expect(navigate).toHaveBeenCalledWith(['/events', 'e9']);
  });
});
