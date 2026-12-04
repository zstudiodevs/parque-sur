import { HttpErrorResponse } from '@angular/common/http';
import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable, of, throwError } from 'rxjs';
import {
  testEnrollment,
  testMember,
  testMembership,
} from '../components/membership/membership.testing';
import { MembershipsService } from '../services/memberships.service';
import { Membership } from '../types/membership.type';
import { AppNotification } from '../types/notification.type';
import { User } from '../types/user.type';
import { AuthStore } from './auth.store';
import { NotificationsStore } from './notifications.store';
import { ENROLL_DISMISSED_KEY, OnboardingStore } from './onboarding.store';

const user = { id: 'u1', firstName: 'Ana', lastName: 'Pérez' } as User;
const notFound = () =>
  throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'NoMembership' } }));

describe('OnboardingStore', () => {
  let getMine: ReturnType<typeof vi.fn>;
  const lastReceived = signal<AppNotification | null>(null);

  async function setup(mine: () => Observable<Membership>) {
    getMine = vi.fn().mockImplementation(mine);
    lastReceived.set(null);
    TestBed.configureTestingModule({
      providers: [
        { provide: MembershipsService, useValue: { getMine } },
        { provide: NotificationsStore, useValue: { lastReceived } },
      ],
    });
    TestBed.inject(AuthStore).setUser(user);
    const store = TestBed.inject(OnboardingStore);
    store.step();
    await TestBed.inject(ApplicationRef).whenStable();
    return store;
  }

  afterEach(() => localStorage.clear());

  it('asks to request a membership when the user never had one', async () => {
    const store = await setup(notFound);
    expect(store.membership()).toBeNull();
    expect(store.step()).toBe('request');
    expect(store.needsAttention()).toBe(true);
  });

  it('does not guess when the membership cannot be loaded', async () => {
    const store = await setup(() => throwError(() => new HttpErrorResponse({ status: 500 })));
    expect(store.step()).toBeNull();
    expect(store.needsAttention()).toBe(false);
  });

  it('does not draw attention while the request is pending', async () => {
    const store = await setup(() => of(testMembership({ status: 'Pending' })));
    expect(store.step()).toBe('pending');
    expect(store.needsAttention()).toBe(false);
  });

  it('reloads when a notification arrives', async () => {
    const store = await setup(() => of(testMembership({ status: 'Pending' })));
    getMine.mockReturnValue(of(testMembership()));
    lastReceived.set({ id: 'n1' } as AppNotification);
    await TestBed.inject(ApplicationRef).whenStable();
    expect(store.step()).toBe('enroll');
  });

  it('takes the changes made on other screens', async () => {
    const store = await setup(() => of(testMembership()));
    store.set(testMembership({ members: [testMember({ enrollments: [testEnrollment()] })] }));
    expect(store.step()).toBe('done');
    expect(store.needsAttention()).toBe(false);
  });

  it('remembers that the member does not want to enroll for now', async () => {
    const store = await setup(() => of(testMembership()));
    expect(store.needsAttention()).toBe(true);

    store.dismissEnroll();

    expect(store.enrollDismissed()).toBe(true);
    expect(store.needsAttention()).toBe(false);
    expect(JSON.parse(localStorage.getItem(ENROLL_DISMISSED_KEY)!)).toEqual(['ms1']);
  });

  it('reads the dismissed memberships from a previous visit', async () => {
    localStorage.setItem(ENROLL_DISMISSED_KEY, JSON.stringify(['ms1']));
    const store = await setup(() => of(testMembership()));
    expect(store.enrollDismissed()).toBe(true);
  });

  it('ignores broken stored data', async () => {
    localStorage.setItem(ENROLL_DISMISSED_KEY, '{nope');
    const store = await setup(() => of(testMembership()));
    expect(store.enrollDismissed()).toBe(false);
  });
});
