import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CoachesService } from '../../services/coaches.service';
import { CommitteesService } from '../../services/committees.service';
import { AuthStore } from '../../stores/auth.store';
import { NotificationsStore } from '../../stores/notifications.store';
import { OnboardingStore } from '../../stores/onboarding.store';
import { CoachDashboard } from '../../types/coach.type';
import { CommitteeDashboard } from '../../types/committee.type';
import { MainLayout } from './main-layout';

describe('MainLayout', () => {
  let fixture: ComponentFixture<MainLayout>;
  let el: HTMLElement;
  let notifications: {
    connect: ReturnType<typeof vi.fn>;
    unreadCount: ReturnType<typeof signal<number>>;
  };
  let auth: { logout: ReturnType<typeof vi.fn> };

  const needsAttention = signal(false);

  async function render(
    coach: Observable<CoachDashboard> = of({ sports: [] }),
    committee: Observable<CommitteeDashboard> = of({ sports: [] }),
  ) {
    notifications = { connect: vi.fn().mockResolvedValue(undefined), unreadCount: signal(3) };
    auth = { logout: vi.fn().mockReturnValue(of(undefined)) };
    await TestBed.configureTestingModule({
      imports: [MainLayout],
      providers: [
        provideRouter([]),
        { provide: NotificationsStore, useValue: notifications },
        { provide: AuthService, useValue: auth },
        { provide: CoachesService, useValue: { getMine: () => coach } },
        { provide: CommitteesService, useValue: { getMine: () => committee } },
        { provide: OnboardingStore, useValue: { needsAttention } },
      ],
    }).compileComponents();
    TestBed.inject(AuthStore).setUser({
      id: 'u1',
      firstName: 'Ana',
      lastName: 'Pérez',
      email: 'ana@parquesur.test',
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
    fixture = TestBed.createComponent(MainLayout);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const coachLinks = () => el.querySelectorAll('app-side-nav [aria-label="Mis categorías"]');
  const committeeLinks = () => el.querySelectorAll('app-side-nav [aria-label="Subcomisión"]');

  afterEach(() => {
    localStorage.clear();
    needsAttention.set(false);
  });

  it('connects to the notifications and shows the user initials', async () => {
    await render();

    expect(notifications.connect).toHaveBeenCalledTimes(1);
    expect(el.querySelector('.avatar')?.textContent?.trim()).toBe('AP');
    expect(el.querySelector('app-notifications-button')).not.toBeNull();
  });

  it('shows the coach section only to who trains a category', async () => {
    await render(
      of({
        sports: [
          { sportId: 's1', sportName: 'Hockey', activeCount: 0, pendingCount: 0, categories: [] },
        ],
      }),
    );

    expect(coachLinks()).toHaveLength(1);
  });

  it('hides the coach section when the user does not train or it cannot be known', async () => {
    await render(of({ sports: [] }));
    expect(coachLinks()).toHaveLength(0);

    TestBed.resetTestingModule();
    await render(throwError(() => new HttpErrorResponse({ status: 500 })));
    expect(coachLinks()).toHaveLength(0);
  });

  it('shows the committee section only to who is in a sport committee', async () => {
    await render(
      of({ sports: [] }),
      of({
        sports: [
          {
            sportId: 's1',
            sportName: 'Hockey',
            from: '2026-09-01',
            activeCount: 0,
            pendingCount: 0,
            categories: [],
          },
        ],
      }),
    );
    expect(committeeLinks()).toHaveLength(1);
    expect(coachLinks()).toHaveLength(0);
    expect(el.querySelector('app-side-nav #nav-coach')?.textContent).toBe('Subcomisión');

    TestBed.resetTestingModule();
    await render(
      of({ sports: [] }),
      throwError(() => new HttpErrorResponse({ status: 500 })),
    );
    expect(committeeLinks()).toHaveLength(0);
  });

  it('logs out from the user menu and goes to the login', async () => {
    await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    el.querySelector<HTMLButtonElement>('.avatar')!.click();
    await fixture.whenStable();
    expect(document.querySelector('.menu-header')?.textContent).toContain('ana@parquesur.test');
    [...document.querySelectorAll<HTMLButtonElement>('button[mat-menu-item]')]
      .find((b) => b.textContent?.includes('Cerrar sesión'))!
      .click();

    expect(auth.logout).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/login');
  });

  it('marks "Mi afiliación" while there is a pending step to become a member', async () => {
    await render();
    expect(el.querySelectorAll('.attention-dot')).toHaveLength(0);

    needsAttention.set(true);
    await fixture.whenStable();

    // En el sidenav y en la barra inferior
    expect(el.querySelectorAll('.attention-dot')).toHaveLength(2);
  });
});
