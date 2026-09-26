import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Member, MembershipStatus } from '../../types/membership.type';
import { MemberList } from './member-list';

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
  ...overrides,
});

const members: Member[] = [
  member({ id: 'h', isHolder: true, firstName: 'Titular', memberNumber: 1 }),
  member({ id: 'gone', firstName: 'Ex', status: 'Removed' }),
  member({ id: 'kid', userId: null, email: null, firstName: 'Sol', status: 'Pending', birthDate: '2018-05-05' }),
];

describe('MemberList', () => {
  let fixture: ComponentFixture<MemberList>;
  let el: HTMLElement;

  const render = async (mode: 'holder' | 'admin' | 'readonly', status: MembershipStatus = 'Active') => {
    fixture = TestBed.createComponent(MemberList);
    fixture.componentRef.setInput('members', members);
    fixture.componentRef.setInput('membershipStatus', status);
    fixture.componentRef.setInput('mode', mode);
    el = fixture.nativeElement;
    await fixture.whenStable();
  };
  const names = () => [...el.querySelectorAll('.name')].map((n) => n.textContent?.replace(/\s+/g, ' ').trim());
  const menus = () => el.querySelectorAll('button[aria-label^="Acciones"]').length;
  const openMenu = (index: number) => {
    el.querySelectorAll<HTMLButtonElement>('button[aria-label^="Acciones"]')[index].click();
    fixture.detectChanges();
    return [...document.querySelectorAll('.mat-mdc-menu-panel button')].map((b) => b.textContent?.trim());
  };

  beforeEach(() => TestBed.configureTestingModule({ imports: [MemberList] }).compileComponents());

  it('lists living members first, marking the holder and the minors without account', async () => {
    await render('readonly');
    expect(names()).toEqual(['Titular Pérez Titular', 'Sol Pérez', 'Ex Pérez']);
    expect(el.textContent).toContain('Sin cuenta');
    expect(el.textContent).toContain('N.º 1');
    expect(menus()).toBe(0);
  });

  it('lets the holder remove other living members, but not the holder', async () => {
    await render('holder');
    expect(menus()).toBe(1);
    expect(openMenu(0)).toEqual(['person_removeQuitar del grupo']);
  });

  it('lets an admin review members added to an active membership', async () => {
    await render('admin');
    const emitted: string[] = [];
    fixture.componentInstance.approve.subscribe((m) => emitted.push(m.id));

    expect(openMenu(0)).toEqual(['check_circleAprobar', 'cancelRechazar', 'person_removeQuitar del grupo']);
    document.querySelector<HTMLButtonElement>('.mat-mdc-menu-panel button')!.click();
    expect(emitted).toEqual(['kid']);
  });

  it('offers no actions once the membership has ended', async () => {
    await render('admin', 'Cancelled');
    expect(menus()).toBe(0);
  });
});
