import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CoachesService } from '../../services/coaches.service';
import { AuthStore } from '../../stores/auth.store';
import { NotificationsStore } from '../../stores/notifications.store';
import { CoachDashboard } from '../../types/coach.type';
import { MainLayout } from './main-layout';

describe('MainLayout', () => {
  let fixture: ComponentFixture<MainLayout>;
  let el: HTMLElement;
  let notifications: {
    connect: ReturnType<typeof vi.fn>;
    unreadCount: ReturnType<typeof signal<number>>;
  };
  let auth: { logout: ReturnType<typeof vi.fn> };

  async function render(coach: Observable<CoachDashboard> = of({ sports: [] })) {
    notifications = { connect: vi.fn().mockResolvedValue(undefined), unreadCount: signal(3) };
    auth = { logout: vi.fn().mockReturnValue(of(undefined)) };
    await TestBed.configureTestingModule({
      imports: [MainLayout],
      providers: [
        provideRouter([]),
        { provide: NotificationsStore, useValue: notifications },
        { provide: AuthService, useValue: auth },
        { provide: CoachesService, useValue: { getMine: () => coach } },
      ],
    }).compileComponents();
    TestBed.inject(AuthStore).setUser({
      id: 'u1',
      firstName: 'Ana',
      lastName: 'Pérez',
      email: 'ana@parquesur.test',
      address: 'Calle 1',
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

  afterEach(() => localStorage.clear());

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
});
