import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { Observable, of, throwError } from 'rxjs';
import { MembershipsService } from '../../services/memberships.service';
import { PlansService } from '../../services/plans.service';
import { SportsService } from '../../services/sports.service';
import { AuthStore } from '../../stores/auth.store';
import { OnboardingStore } from '../../stores/onboarding.store';
import { testEnrollment, testSport } from '../../components/membership/membership.testing';
import { EnrollDialog } from '../../components/membership/enroll-dialog';
import { Member, Membership, Plan } from '../../types/membership.type';
import { User } from '../../types/user.type';
import { MyMembership } from './my-membership';

const plans: Plan[] = [
  {
    id: 'ind',
    name: 'Individual',
    kind: 'Individual',
    description: null,
    isPublic: true,
    isBonified: false,
    isActive: true,
    currentFee: { id: 'f1', amount: 20000, validFrom: '2026-01-01' },
  },
  {
    id: 'fam',
    name: 'Grupo familiar',
    kind: 'Family',
    description: 'Titular y familia',
    isPublic: true,
    isBonified: false,
    isActive: true,
    currentFee: null,
  },
];

const user = (birthDate: string): User => ({
  id: 'u1',
  firstName: 'Ana',
  lastName: 'Pérez',
  email: 'ana@example.com',
  address: 'Rosario - Calle 1',
  street: 'Calle',
  streetNumber: '1',
  unit: null,
  city: 'Rosario',
  birthDate,
  gender: 'Female',
  phoneNumber: '+5493410000000',
  whatsAppConsentAt: null,
});

const member = (overrides: Partial<Member>): Member => ({
  id: 'm',
  userId: 'u1',
  memberNumber: null,
  status: 'Pending',
  isHolder: true,
  firstName: 'Ana',
  lastName: 'Pérez',
  email: 'ana@example.com',
  birthDate: '1990-01-01',
  gender: 'Female',
  joinedAt: '2026-01-01T00:00:00Z',
  enrollments: [],
  ...overrides,
});

const membership = (overrides: Partial<Membership>): Membership => ({
  id: 'ms1',
  status: 'Pending',
  plan: { id: 'fam', name: 'Grupo familiar', kind: 'Family', isBonified: false },
  currentFee: { id: 'f2', amount: 35000, validFrom: '2026-01-01' },
  requestedAt: '2026-09-20T10:00:00Z',
  reviewedAt: null,
  rejectionReason: null,
  members: [member({})],
  sportFees: [],
  monthlyTotal: 35000,
  ...overrides,
});

const notFound = () =>
  throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'NoMembership' } }));

describe('MyMembership', () => {
  let fixture: ComponentFixture<MyMembership>;
  let el: HTMLElement;
  let membershipsService: { getMine: ReturnType<typeof vi.fn> };
  let onboarding: { set: ReturnType<typeof vi.fn> };
  let sportsService: { getSports: ReturnType<typeof vi.fn> };
  let dialog: { open: ReturnType<typeof vi.fn> };

  const render = async (
    mine: Observable<Membership>,
    birthDate = '1990-01-01',
    queryParams: { bienvenida?: string; inscribir?: string } = {},
  ) => {
    membershipsService = { getMine: vi.fn().mockReturnValue(mine) };
    onboarding = { set: vi.fn() };
    sportsService = { getSports: vi.fn().mockReturnValue(of([testSport()])) };
    dialog = { open: vi.fn().mockReturnValue({ afterClosed: () => of(undefined) }) };
    await TestBed.configureTestingModule({
      imports: [MyMembership],
      providers: [
        { provide: MembershipsService, useValue: membershipsService },
        { provide: PlansService, useValue: { getPlans: () => of(plans) } },
        { provide: SportsService, useValue: sportsService },
        { provide: OnboardingStore, useValue: onboarding },
        { provide: MatDialog, useValue: dialog },
      ],
    }).compileComponents();
    TestBed.inject(AuthStore).setUser(user(birthDate));
    fixture = TestBed.createComponent(MyMembership);
    for (const [name, value] of Object.entries(queryParams)) {
      fixture.componentRef.setInput(name, value);
    }
    el = fixture.nativeElement;
    await fixture.whenStable();
  };
  const text = () => el.textContent?.replace(/\s+/g, ' ') ?? '';
  const requestButtons = () =>
    [...el.querySelectorAll<HTMLButtonElement>('.plan button')].map((b) => b.disabled);

  it('offers the plans when the user has no membership', async () => {
    await render(notFound());
    expect(text()).toContain('tienes que ser socio');
    expect(text()).toContain('$ 20.000');
    expect(text()).toContain('Cuota a confirmar');
    expect(requestButtons()).toEqual([false, false]);
  });

  it('does not let minors request a family plan', async () => {
    await render(notFound(), '2010-01-01');
    expect(requestButtons()).toEqual([false, true]);
    expect(text()).toContain('debe ser mayor de 18 años');
  });

  it('shows the rejection reason and lets the user request again', async () => {
    await render(of(membership({ status: 'Rejected', rejectionReason: 'Falta el DNI' })));
    expect(text()).toContain('«Falta el DNI»');
    expect(el.querySelectorAll('.plan').length).toBe(2);
  });

  it('shows a pending family membership with the holder tools', async () => {
    await render(of(membership({})));
    expect(text()).toContain('Solicitud en revisión');
    expect(text()).toContain('$ 35.000');
    expect(text()).toContain('Grupo familiar');
    expect(el.querySelector('button[mat-button]')?.textContent).toContain('Sumar');
    expect(text()).toContain('Retirar solicitud');
  });

  it('lets members who are not the holder manage only their own sports', async () => {
    await render(
      of(
        membership({
          status: 'Active',
          members: [
            member({
              id: 'h',
              userId: 'other',
              firstName: 'Luis',
              isHolder: true,
              status: 'Active',
              memberNumber: 7,
            }),
            member({ id: 'me', isHolder: false, status: 'Active', memberNumber: 8 }),
          ],
        }),
      ),
    );
    expect(text()).toContain('N.º 8');
    expect(text()).toContain('El grupo lo gestiona Luis Pérez');
    expect(text()).not.toContain('Retirar solicitud');
    // Solo su propia fila tiene acciones (inscribirse), y el botón de la sección la inscribe a ella directamente
    const actions = [...el.querySelectorAll('button[aria-label^="Acciones"]')].map((b) =>
      b.getAttribute('aria-label'),
    );
    expect(actions).toEqual(['Acciones de Ana']);
    expect(text()).toContain('Inscribir a un deporte');
    expect(text()).not.toContain('Sumar');
  });

  it('shows the monthly fee breakdown with the active sports', async () => {
    await render(
      of(
        membership({
          status: 'Active',
          monthlyTotal: 50000,
          sportFees: [
            {
              enrollmentId: 'e1',
              memberId: 'm',
              sportId: 's1',
              sportName: 'Hockey',
              amount: 15000,
              isBonified: false,
            },
          ],
        }),
      ),
    );
    expect(text()).toContain('$ 50.000');
    expect(text()).toContain('Cuota social · Grupo familiar$ 35.000');
    expect(text()).toContain('Hockey · Ana$ 15.000');
    expect(text()).toContain('Total mensual$ 50.000');
  });

  describe('guiding the member', () => {
    const activeAlone = (enrollments = [] as ReturnType<typeof testEnrollment>[]) =>
      membership({
        status: 'Active',
        plan: { id: 'ind', name: 'Individual', kind: 'Individual', isBonified: false },
        members: [member({ status: 'Active', memberNumber: 5, enrollments })],
      });

    it('welcomes a new user and shows the sports of the club next to the plans', async () => {
      await render(notFound(), '1990-01-01', { bienvenida: 'true' });
      expect(text()).toContain('¡Te damos la bienvenida, Ana!');
      expect(text()).toContain('Deportes del club');
      expect(text()).toContain('+ $ 15.000 / mes');
      expect(onboarding.set).toHaveBeenCalledWith(null);
    });

    it('does not welcome without the parameter, nor members', async () => {
      await render(notFound());
      expect(text()).not.toContain('bienvenida');
      expect(text()).toContain('Deportes del club');
    });

    it('highlights choosing a sport for a member without enrollments', async () => {
      await render(of(activeAlone()));
      expect(text()).toContain('Elige tu deporte');
      expect(el.querySelector('.enroll-cta app-sports-catalog')).toBeTruthy();
      expect(dialog.open).not.toHaveBeenCalled();

      const cta = el.querySelector<HTMLButtonElement>('.enroll-cta button')!;
      expect(cta.textContent).toContain('Inscribirme');
      cta.click();
      expect(dialog.open).toHaveBeenCalledWith(EnrollDialog, expect.anything());
    });

    it('opens the enrollment dialog when coming to enroll', async () => {
      await render(of(activeAlone()), '1990-01-01', { inscribir: 'true' });
      expect(dialog.open).toHaveBeenCalledTimes(1);
      expect(dialog.open.mock.calls[0][1].data.member.id).toBe('m');
    });

    it('does not insist once enrolled', async () => {
      await render(of(activeAlone([testEnrollment({ memberId: 'm' })])), '1990-01-01', {
        inscribir: 'true',
      });
      expect(el.querySelector('.enroll-cta')).toBeNull();
      expect(sportsService.getSports).not.toHaveBeenCalled();
      expect(dialog.open).not.toHaveBeenCalled();
    });

    it('lets the holder choose whom to enroll', async () => {
      await render(
        of(
          membership({
            status: 'Active',
            members: [
              member({ status: 'Active' }),
              member({
                id: 'k',
                userId: null,
                isHolder: false,
                status: 'Active',
                firstName: 'Lucía',
              }),
            ],
          }),
        ),
        '1990-01-01',
        { inscribir: 'true' },
      );
      expect(el.querySelector('.enroll-cta button')?.textContent).toContain(
        'Inscribir a un deporte',
      );
      expect(dialog.open).not.toHaveBeenCalled();
    });
  });
});
