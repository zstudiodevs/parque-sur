import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { testMembership, testSport } from '../../components/membership/membership.testing';
import { callup, match } from '../../components/match/match.testing';
import { MatchesService } from '../../services/matches.service';
import { SportEventsService } from '../../services/sport-events.service';
import { TrainingsService } from '../../services/trainings.service';
import { attendee, sportEvent } from '../../components/sport-event/sport-event.testing';
import { SportEvent } from '../../types/sport-event.type';
import { AuthStore } from '../../stores/auth.store';
import { NotificationsStore } from '../../stores/notifications.store';
import { OnboardingStore } from '../../stores/onboarding.store';
import { SportsService } from '../../services/sports.service';
import { Membership } from '../../types/membership.type';
import { OnboardingStep } from '../../utils/onboarding';
import { Match } from '../../types/match.type';
import { AppNotification } from '../../types/notification.type';
import { TrainingOccurrence } from '../../types/training.type';
import { Home } from './home';

const training = (overrides: Partial<TrainingOccurrence> = {}): TrainingOccurrence => ({
  slotId: 't1',
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Sub 14',
  categoryGender: 'Female',
  date: '2026-09-29',
  startTime: '18:00:00',
  endTime: '19:30:00',
  location: 'Cancha 1',
  isCancelled: false,
  cancelReason: null,
  canManage: false,
  players: ['Lucía'],
  ...overrides,
});

const mine = match({ callups: [callup({ isMine: true, canRespond: true })] });

describe('Home', () => {
  let fixture: ComponentFixture<Home>;
  let el: HTMLElement;
  let matches: { getMine: ReturnType<typeof vi.fn>; respond: ReturnType<typeof vi.fn> };
  let trainings: { getMine: ReturnType<typeof vi.fn> };
  let events: { getMine: ReturnType<typeof vi.fn>; respond: ReturnType<typeof vi.fn> };
  let snackBar: { open: ReturnType<typeof vi.fn> };
  const lastReceived = signal<AppNotification | null>(null);
  const onboarding = {
    step: signal<OnboardingStep | null>('done'),
    membership: signal<Membership | null | undefined>(testMembership()),
    enrollDismissed: signal(false),
    dismissEnroll: vi.fn(),
  };
  let sports: { getSports: ReturnType<typeof vi.fn> };

  async function render(
    agenda: Observable<Match[]> = of([mine]),
    week: Observable<TrainingOccurrence[]> = of([training()]),
    upcomingEvents: Observable<SportEvent[]> = of([]),
  ) {
    matches = { getMine: vi.fn().mockReturnValue(agenda), respond: vi.fn() };
    trainings = { getMine: vi.fn().mockReturnValue(week) };
    events = { getMine: vi.fn().mockReturnValue(upcomingEvents), respond: vi.fn() };
    snackBar = { open: vi.fn() };
    lastReceived.set(null);
    sports = {
      getSports: vi
        .fn()
        .mockReturnValue(of([testSport(), testSport({ id: 's2', name: 'Fútbol' })])),
    };
    await TestBed.configureTestingModule({
      imports: [Home],
      providers: [
        provideRouter([]),
        { provide: MatchesService, useValue: matches },
        { provide: TrainingsService, useValue: trainings },
        { provide: SportEventsService, useValue: events },
        { provide: NotificationsStore, useValue: { lastReceived } },
        { provide: MatSnackBar, useValue: snackBar },
        { provide: OnboardingStore, useValue: onboarding },
        { provide: SportsService, useValue: sports },
      ],
    }).compileComponents();
    TestBed.inject(AuthStore).setUser({
      id: 'u1',
      firstName: 'Ana',
      lastName: 'Pérez',
      email: 'ana@example.com',
      address: 'Rosario - Calle 1',
      street: 'Calle',
      streetNumber: '1',
      unit: null,
      city: 'Rosario',
      birthDate: '1990-01-01',
      gender: 'Female',
      phoneNumber: '+5493410000000',
      whatsAppConsentAt: null,
    });
    fixture = TestBed.createComponent(Home);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const button = (label: string) =>
    [...el.querySelectorAll<HTMLButtonElement>('app-match-card button')].find(
      // El texto incluye el nombre del icono ("checkVa")
      (b) => b.textContent?.trim().endsWith(label),
    )!;

  afterEach(() => {
    localStorage.clear();
    onboarding.step.set('done');
    onboarding.membership.set(testMembership());
    onboarding.enrollDismissed.set(false);
    onboarding.dismissEnroll.mockReset();
  });

  const text = () => el.textContent?.replace(/\s+/g, ' ') ?? '';

  it('invites a user without membership to become a member, without the empty schedule', async () => {
    onboarding.step.set('request');
    onboarding.membership.set(null);
    await render();

    expect(text()).toContain('Hazte socio de Parque Sur');
    expect(text()).toContain('Deportes del club: Hockey, Fútbol.');
    expect(el.querySelector('app-match-card')).toBeNull();
    expect(text()).not.toContain('Próximos partidos');
    expect(matches.getMine).not.toHaveBeenCalled();
    expect(trainings.getMine).not.toHaveBeenCalled();
  });

  it('tells a family holder with a pending request that the group can be completed', async () => {
    onboarding.step.set('pending');
    onboarding.membership.set(
      testMembership({
        status: 'Pending',
        plan: { id: 'f', name: 'Familiar', kind: 'Family', isBonified: false },
      }),
    );
    await render();

    expect(text()).toContain('Tu solicitud está en revisión');
    expect(text()).toContain('puedes sumar a tu grupo familiar');
    expect(sports.getSports).not.toHaveBeenCalled();
    expect(matches.getMine).not.toHaveBeenCalled();
  });

  it('invites a new member to choose a sport above the schedule', async () => {
    onboarding.step.set('enroll');
    await render();

    expect(text()).toContain('¡Ya eres socio! Elige tu deporte');
    expect(el.querySelectorAll('app-match-card')).toHaveLength(1);

    [...el.querySelectorAll<HTMLButtonElement>('app-onboarding-card button')]
      .find((b) => b.textContent?.includes('Ahora no'))!
      .click();
    expect(onboarding.dismissEnroll).toHaveBeenCalled();
  });

  it('does not insist once the member said not now', async () => {
    onboarding.step.set('enroll');
    onboarding.enrollDismissed.set(true);
    await render();

    expect(el.querySelector('app-onboarding-card')).toBeNull();
  });

  it('shows the schedule when the membership could not be loaded', async () => {
    onboarding.step.set(null);
    onboarding.membership.set(undefined);
    await render();

    expect(el.querySelector('app-onboarding-card')).toBeNull();
    expect(el.querySelectorAll('app-match-card')).toHaveLength(1);
  });

  it('greets the user and shows the upcoming matches and the week trainings', async () => {
    await render();

    expect(el.querySelector('h1')?.textContent).toContain('Hola, Ana');
    expect(el.querySelectorAll('app-match-card')).toHaveLength(1);
    expect(trainings.getMine).toHaveBeenCalledWith(7);
    const row = el.querySelector('.week li')!.textContent!.replace(/\s+/g, ' ');
    expect(row).toContain('Sub 14 · 18:00–19:30');
    expect(row).toContain('Hockey · Cancha 1 · Lucía');
  });

  it('marks cancelled trainings with the reason', async () => {
    await render(of([]), of([training({ isCancelled: true, cancelReason: 'Lluvia' })]));

    expect(el.querySelector('.week li')?.classList).toContain('cancelled');
    expect(el.querySelector('.badge.negative')?.textContent?.trim()).toBe('Suspendido: Lluvia');
  });

  it('explains when there is nothing ahead', async () => {
    await render(of([]), of([]));

    expect(el.textContent).toContain('No tienes partidos por delante.');
    expect(el.textContent).toContain('No hay entrenamientos esta semana');
  });

  it('shows the errors of each section', async () => {
    const error = () => throwError(() => new HttpErrorResponse({ status: 500 }));
    await render(error(), error());

    expect(el.querySelectorAll('[role=alert]')).toHaveLength(2);
  });

  it('answers a callup and shows the updated match', async () => {
    await render();
    matches.respond.mockReturnValue(
      of(
        match({ confirmedCount: 1, pendingCount: 0, callups: [callup({ response: 'Confirmed' })] }),
      ),
    );

    button('Va').click();
    await fixture.whenStable();

    expect(matches.respond).toHaveBeenCalledWith('m1', 'p1', 'Confirmed');
    expect(snackBar.open).toHaveBeenCalledWith('Asistencia confirmada', undefined, {
      duration: 3000,
    });
    expect(el.querySelector('app-match-card button')).toBeNull();
  });

  it('shows why an answer failed', async () => {
    await render();
    matches.respond.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { status: 400, code: 'MatchAlreadyStarted' },
          }),
      ),
    );

    button('No va').click();
    await fixture.whenStable();

    expect(matches.respond).toHaveBeenCalledWith('m1', 'p1', 'Declined');
    expect(snackBar.open).toHaveBeenCalledWith(expect.any(String), 'Cerrar', { duration: 5000 });
  });

  it('reloads when a notification arrives', async () => {
    await render();

    lastReceived.set({
      id: 'n1',
      type: 'MatchCallup',
      title: 'Te citaron',
      body: '',
      link: '/matches/m2',
      createdAt: '2026-09-27T15:00:00Z',
      readAt: null,
    });
    await fixture.whenStable();

    expect(matches.getMine).toHaveBeenCalledTimes(2);
    expect(trainings.getMine).toHaveBeenCalledTimes(2);
  });

  it('hides the events section when there are none', async () => {
    await render();

    expect(events.getMine).toHaveBeenCalled();
    expect(el.textContent).not.toContain('Próximos eventos');
  });

  it('shows the upcoming events and answers them', async () => {
    const event = sportEvent({
      startsAt: new Date(Date.now() + 86_400_000).toISOString(),
      attendees: [attendee({ isMine: true, canRespond: true })],
    });
    await render(of([]), of([]), of([event]));
    events.respond.mockReturnValue(of({ ...event, goingCount: 1 }));

    expect(el.textContent).toContain('Próximos eventos');
    const going = el.querySelector<HTMLButtonElement>('app-sport-event-card .answer button')!;
    going.click();
    await fixture.whenStable();

    expect(events.respond).toHaveBeenCalledWith('e1', 'p1', 'Confirmed');
    expect(snackBar.open).toHaveBeenCalledWith('Avisaste que va', undefined, { duration: 3000 });
  });
});
