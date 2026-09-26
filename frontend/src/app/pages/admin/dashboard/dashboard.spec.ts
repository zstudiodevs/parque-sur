import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { MembershipStats } from '../../../types/membership.type';
import { Dashboard } from './dashboard';

const stats: MembershipStats = {
  activeMembers: 6,
  activeMemberships: 4,
  suspendedMemberships: 1,
  pendingMemberships: 2,
  pendingMembers: 0,
  pendingEnrollments: 3,
};

async function render(getStats: ReturnType<typeof vi.fn>) {
  await TestBed.configureTestingModule({
    imports: [Dashboard],
    providers: [provideRouter([]), { provide: MembershipsService, useValue: { getStats } }],
  }).compileComponents();
  const fixture = TestBed.createComponent(Dashboard);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const cards = (el: HTMLElement) =>
  [...el.querySelectorAll('app-stat-card')].map((card) => ({
    text: card.textContent?.replace(/\s+/g, ' ').trim() ?? '',
    href: card.querySelector('a')?.getAttribute('href'),
    attention: !!card.querySelector('.attention'),
  }));

describe('Dashboard', () => {
  it('shows what needs review, highlighting only what is pending', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));
    const [memberships, members, enrollments] = cards(el);

    expect(memberships.text).toContain('Afiliaciones pendientes');
    expect(memberships.text).toContain('2');
    expect(memberships.attention).toBe(true);
    expect(members.attention).toBe(false);
    expect(members.href).toBe('/admin/memberships?view=all&status=Active&pendingMembers=true');
    expect(enrollments.href).toBe('/admin/enrollments');
  });

  it('shows the club figures', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));
    const texts = cards(el).map((c) => c.text);

    const members = texts.find((t) => t.includes('Socios activos'));
    expect(members).toContain('6');
    expect(members).toContain('En 4 afiliaciones activas');
    expect(texts.find((t) => t.includes('Afiliaciones suspendidas'))).toContain('1');
  });

  it('says everything is up to date when nothing is pending', async () => {
    const el = await render(
      vi
        .fn()
        .mockReturnValue(
          of({ ...stats, pendingMemberships: 0, pendingMembers: 0, pendingEnrollments: 0 }),
        ),
    );

    expect(el.textContent).toContain('Todo al día');
    expect(cards(el).some((c) => c.text.includes('pendientes'))).toBe(false);
  });

  it('shows the error on each card when the stats fail', async () => {
    const el = await render(vi.fn().mockReturnValue(throwError(() => new Error('boom'))));

    expect(el.querySelectorAll('.hint.error').length).toBe(cards(el).length);
    expect(el.textContent).not.toContain('Todo al día');
  });
});
