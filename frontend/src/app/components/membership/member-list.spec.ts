import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Enrollment, Member, MembershipStatus } from '../../types/membership.type';
import { MemberList } from './member-list';

const enrollment = (overrides: Partial<Enrollment>): Enrollment => ({
  id: 'e',
  memberId: 'm',
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: '1ra A',
  categoryGender: 'Female',
  status: 'Active',
  requestedAt: '2026-01-01T00:00:00Z',
  reviewedAt: null,
  rejectionReason: null,
  endedAt: null,
  isBonified: false,
  ...overrides,
});

const member = (overrides: Partial<Member>): Member => ({
  id: 'm',
  userId: 'u',
  memberNumber: null,
  status: 'Active',
  isHolder: false,
  firstName: 'Ana',
  lastName: 'Pérez',
  email: 'ana@example.com',
  birthDate: '1990-01-01',
  gender: 'Female',
  joinedAt: '2026-01-01T00:00:00Z',
  enrollments: [],
  ...overrides,
});

const members: Member[] = [
  member({
    id: 'h',
    userId: 'holder',
    isHolder: true,
    firstName: 'Titular',
    memberNumber: 1,
    enrollments: [
      enrollment({ id: 'e1', memberId: 'h' }),
      enrollment({ id: 'e-old', memberId: 'h', sportName: 'Básquet', status: 'Ended' }),
    ],
  }),
  member({ id: 'gone', userId: 'gone-user', firstName: 'Ex', status: 'Removed' }),
  member({
    id: 'kid',
    userId: null,
    email: null,
    firstName: 'Sol',
    status: 'Pending',
    birthDate: '2018-05-05',
    enrollments: [
      enrollment({
        id: 'e2',
        memberId: 'kid',
        status: 'Rejected',
        rejectionReason: 'Sin cupo',
        categoryName: 'Mini',
      }),
    ],
  }),
];

describe('MemberList', () => {
  let fixture: ComponentFixture<MemberList>;
  let el: HTMLElement;

  const render = async (
    mode: 'holder' | 'admin' | 'readonly',
    status: MembershipStatus = 'Active',
    selfUserId: string | null = null,
  ) => {
    fixture = TestBed.createComponent(MemberList);
    fixture.componentRef.setInput('members', members);
    fixture.componentRef.setInput('membershipStatus', status);
    fixture.componentRef.setInput('mode', mode);
    fixture.componentRef.setInput('selfUserId', selfUserId);
    el = fixture.nativeElement;
    await fixture.whenStable();
  };
  const text = () => el.textContent?.replace(/\s+/g, ' ') ?? '';
  const names = () =>
    [...el.querySelectorAll('.name')].map((n) => n.textContent?.replace(/\s+/g, ' ').trim());
  const menuButtons = (label: string) =>
    [...el.querySelectorAll<HTMLButtonElement>('button')].filter((b) =>
      b.getAttribute('aria-label')?.startsWith(label),
    );
  /** Abre el menú y devuelve los textos de sus opciones (solo del último panel abierto). */
  const openMenu = (button: HTMLButtonElement) => {
    button.click();
    fixture.detectChanges();
    return [...lastPanel().querySelectorAll('button')].map((b) => b.textContent?.trim());
  };
  const lastPanel = () =>
    [...document.querySelectorAll<HTMLElement>('.mat-mdc-menu-panel')].at(-1)!;

  beforeEach(() => TestBed.configureTestingModule({ imports: [MemberList] }).compileComponents());

  it('lists living members first with their sports, hiding ended enrollments', async () => {
    await render('readonly');
    expect(names()).toEqual(['Titular Pérez Titular', 'Sol Pérez', 'Ex Pérez']);
    expect(text()).toContain('Sin cuenta');
    expect(text()).toContain('Hockey · 1ra A');
    expect(text()).toContain('«Sin cupo»');
    expect(text()).not.toContain('Básquet');
    expect(menuButtons('Acciones').length).toBe(0);
  });

  it('lets the holder enroll active members, remove others and drop sports', async () => {
    await render('holder');
    expect(openMenu(menuButtons('Acciones de Titular')[0])).toEqual([
      'sportsInscribir a un deporte',
    ]);
    expect(openMenu(menuButtons('Acciones de Sol')[0])).toEqual(['person_removeQuitar del grupo']);
    expect(menuButtons('Acciones de Hockey de Titular').length).toBe(1);
  });

  it('lets a member without holder rights manage only their own sports', async () => {
    await render('readonly', 'Active', 'holder');
    const emitted: string[] = [];
    fixture.componentInstance.endEnrollment.subscribe(({ enrollment }) =>
      emitted.push(enrollment.id),
    );

    const [own] = menuButtons('Acciones de Hockey de Titular');
    expect(openMenu(own)).toEqual(['logoutDar de baja']);
    lastPanel().querySelector<HTMLButtonElement>('button')!.click();
    expect(emitted).toEqual(['e1']);
    expect(menuButtons('Acciones de Sol').length).toBe(0);
  });

  it('lets an admin review members and change categories', async () => {
    await render('admin');
    const emitted: string[] = [];
    fixture.componentInstance.approve.subscribe((m) => emitted.push(m.id));

    const kidMenu = menuButtons('Acciones de Sol')[0];
    expect(openMenu(kidMenu)).toEqual([
      'check_circleAprobar',
      'cancelRechazar',
      'person_removeQuitar del grupo',
    ]);
    lastPanel().querySelector<HTMLButtonElement>('button')!.click();
    expect(emitted).toEqual(['kid']);

    expect(openMenu(menuButtons('Acciones de Hockey de Titular')[0])).toEqual([
      'swap_vertCambiar categoría',
      'money_offBonificar arancel',
      'logoutDar de baja',
    ]);
  });

  it('lets an admin bonify a fee or remove the bonification, and shows it to everyone', async () => {
    await render('admin');
    const bonified: string[] = [];
    fixture.componentInstance.bonifyEnrollment.subscribe(({ enrollment }) =>
      bonified.push(enrollment.id),
    );

    openMenu(menuButtons('Acciones de Hockey de Titular')[0]);
    [...lastPanel().querySelectorAll<HTMLButtonElement>('button')]
      .find((b) => b.textContent?.includes('Bonificar arancel'))!
      .click();
    expect(bonified).toEqual(['e1']);
    expect(text()).not.toContain('Bonificado');

    const [holder, ...others] = members;
    fixture.componentRef.setInput('members', [
      { ...holder, enrollments: [{ ...holder.enrollments[0], isBonified: true }] },
      ...others,
    ]);
    await fixture.whenStable();
    const removed: string[] = [];
    fixture.componentInstance.unbonifyEnrollment.subscribe(({ enrollment }) =>
      removed.push(enrollment.id),
    );

    expect(text()).toContain('Bonificado');
    expect(openMenu(menuButtons('Acciones de Hockey de Titular')[0])).toContain(
      'moneyQuitar bonificación',
    );
    [...lastPanel().querySelectorAll<HTMLButtonElement>('button')]
      .find((b) => b.textContent?.includes('Quitar bonificación'))!
      .click();
    expect(removed).toEqual(['e1']);

    // El titular ve el badge, pero no puede bonificar
    fixture.componentRef.setInput('mode', 'holder');
    await fixture.whenStable();
    expect(text()).toContain('Bonificado');
    expect(openMenu(menuButtons('Acciones de Hockey de Titular')[0])).toEqual([
      'logoutDar de baja',
    ]);
  });

  it('offers no actions once the membership has ended', async () => {
    await render('admin', 'Cancelled');
    expect(menuButtons('Acciones').length).toBe(0);
  });
});
