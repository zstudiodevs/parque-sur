import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { BillingService } from '../../../services/billing.service';
import { BillingStats } from '../../../types/billing.type';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { MembershipsService } from '../../../services/memberships.service';
import {
  Alerts,
  CompositionStats,
  MembershipStats,
  RevenueStats,
  SportEnrollmentStats,
  Trends,
} from '../../../types/membership.type';
import { formatMoney as formatMoneyRaw } from '../../../utils/money';
import { Dashboard } from './dashboard';

/** Como en pantalla, pero con espacios normales (el helper `cards` normaliza los espacios duros). */
const formatMoney = (amount: number) => formatMoneyRaw(amount).replace(/\s+/g, ' ');

const stats: MembershipStats = {
  activeMembers: 6,
  activeMemberships: 4,
  suspendedMemberships: 1,
  pendingMemberships: 2,
  pendingMembers: 0,
  pendingEnrollments: 3,
};

const revenue: RevenueStats = {
  planFees: 40000,
  sportFees: 30000,
  total: 70000,
  byPlan: [
    { id: 'p1', name: 'Grupo familiar', count: 2, unitFee: 20000, subtotal: 40000, bonified: 0 },
  ],
  bySport: [
    { id: 's1', name: 'Hockey', count: 2, unitFee: 15000, subtotal: 30000, bonified: 0 },
    { id: 's2', name: 'Básquet', count: 1, unitFee: null, subtotal: 0, bonified: 0 },
  ],
};

const sportStats: SportEnrollmentStats[] = [
  {
    sportId: 's1',
    sportName: 'Hockey',
    isActive: true,
    activeCount: 5,
    pendingCount: 2,
    categories: [
      {
        categoryId: 'c1',
        name: 'Sub 14',
        gender: 'Female',
        isActive: true,
        activeCount: 5,
        pendingCount: 2,
      },
      {
        categoryId: 'c2',
        name: 'Sub 16',
        gender: 'Female',
        isActive: true,
        activeCount: 0,
        pendingCount: 0,
      },
    ],
  },
  {
    sportId: 's2',
    sportName: 'Básquet',
    isActive: false,
    activeCount: 1,
    pendingCount: 0,
    categories: [
      {
        categoryId: 'c3',
        name: 'Premini',
        gender: 'Mixed',
        isActive: false,
        activeCount: 1,
        pendingCount: 0,
      },
    ],
  },
];

const composition: CompositionStats = {
  activeMembers: 6,
  minorsWithoutAccount: 2,
  byPlan: [
    { planId: 'p1', name: 'Grupo familiar', kind: 'Family', memberships: 2, members: 5 },
    { planId: 'p2', name: 'Individual', kind: 'Individual', memberships: 1, members: 1 },
  ],
  byGender: [
    { key: 'Female', count: 3 },
    { key: 'Male', count: 2 },
    { key: 'Unknown', count: 1 },
  ],
  byAgeRange: [
    { key: '0-10', count: 2 },
    { key: '11-14', count: 0 },
    { key: '15-17', count: 1 },
    { key: '18-29', count: 0 },
    { key: '30-49', count: 3 },
    { key: '50+', count: 0 },
  ],
};

const noAlerts: Alerts = {
  turningFifteen: [],
  turningFifteenTotal: 0,
  categoryYear: 2027,
  categoryMismatches: [],
  categoryMismatchTotal: 0,
};

const trends: Trends = {
  months: [
    { month: '2026-08', newMembers: 2, leftMembers: 0, newMemberships: 1, newEnrollments: 1 },
    { month: '2026-09', newMembers: 5, leftMembers: 1, newMemberships: 2, newEnrollments: 1 },
  ],
  averageMembershipApprovalHours: 60,
  averageEnrollmentApprovalHours: null,
  approvalWindowDays: 90,
};

const billing: BillingStats = {
  month: '2026-09',
  isGenerated: true,
  billed: 500000,
  collected: 320000,
  pendingThisMonth: 180000,
  overdueAmount: 95000,
  membershipsUpToDate: 30,
  membershipsWithDebt: 4,
};

async function render(
  getStats: ReturnType<typeof vi.fn>,
  getRevenue: ReturnType<typeof vi.fn> = vi.fn().mockReturnValue(of(revenue)),
  getSportStats: ReturnType<typeof vi.fn> = vi.fn().mockReturnValue(of(sportStats)),
  getComposition: ReturnType<typeof vi.fn> = vi.fn().mockReturnValue(of(composition)),
  getAlerts: ReturnType<typeof vi.fn> = vi.fn().mockReturnValue(of(noAlerts)),
  getTrends: ReturnType<typeof vi.fn> = vi.fn().mockReturnValue(of(trends)),
) {
  await TestBed.configureTestingModule({
    imports: [Dashboard],
    providers: [
      provideRouter([]),
      {
        provide: MembershipsService,
        useValue: { getStats, getRevenue, getComposition, getAlerts, getTrends },
      },
      { provide: EnrollmentsService, useValue: { getStats: getSportStats } },
      { provide: BillingService, useValue: { getStats: vi.fn().mockReturnValue(of(billing)) } },
    ],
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

  it('shows the error on the stats cards without breaking the revenue block', async () => {
    const el = await render(vi.fn().mockReturnValue(throwError(() => new Error('boom'))));
    const all = cards(el);
    const revenueCard = all.find((c) => c.text.includes('Ingreso mensual estimado'))!;

    const statsLabels = ['pendientes', 'Socios activos', 'Afiliaciones suspendidas'];
    const statsCards = all.filter((c) => statsLabels.some((label) => c.text.includes(label)));
    expect(statsCards.length).toBe(5);
    expect(statsCards.every((c) => c.text.includes('—'))).toBe(true);
    expect(el.querySelectorAll('.hint.error').length).toBe(statsCards.length);
    expect(revenueCard.text).toContain(formatMoney(70000));
    expect(el.textContent).not.toContain('Todo al día');
  });

  it('shows the dues of the month, highlighting the overdue debt', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));
    const section = cards(el).filter((c) =>
      ['Deuda vencida', 'Afiliaciones con deuda', 'Cobrado en', 'Falta cobrar'].some((label) =>
        c.text.includes(label),
      ),
    );

    expect(section.map((c) => c.attention)).toEqual([true, false, false, false]);
    expect(section[0].href).toBe('/admin/debtors');
    expect(section[1].text).toContain('30 al día este mes');
    expect(section[2].text).toContain('Cobrado en septiembre');
    expect(section[2].text).toContain(`De ${formatMoney(500000)} facturado`);
  });

  it('shows the estimated revenue with its breakdown by plan and by sport', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));
    const revenueCard = cards(el).find((c) => c.text.includes('Ingreso mensual estimado'))!;
    const [byPlan, bySport] = [
      ...el.querySelectorAll('[aria-labelledby=revenue-title] app-bar-list'),
    ];
    const rows = (list: Element) =>
      [...list.querySelectorAll('li')].map((li) => li.textContent?.replace(/\s+/g, ' ').trim());

    expect(revenueCard.text).toContain(formatMoney(70000));
    expect(revenueCard.text).toContain(
      `Cuota social ${formatMoney(40000)} · Aranceles ${formatMoney(30000)}`,
    );
    expect(rows(byPlan)[0]).toContain(`2 afiliaciones × ${formatMoney(20000)}`);
    expect(bySport.querySelector('a')?.getAttribute('href')).toBe('/admin/sports/s1');
    expect(rows(bySport)[1]).toContain('1 inscripción · sin cuota vigente');
  });

  it('tells how many of each revenue line are bonified', async () => {
    const el = await render(
      vi.fn().mockReturnValue(of(stats)),
      vi.fn().mockReturnValue(
        of({
          ...revenue,
          byPlan: [
            { id: 'p2', name: 'Secretaría', count: 2, unitFee: 30000, subtotal: 0, bonified: 2 },
          ],
          bySport: [
            { id: 's1', name: 'Hockey', count: 3, unitFee: 5000, subtotal: 10000, bonified: 1 },
          ],
        }),
      ),
    );
    const [byPlan, bySport] = [
      ...el.querySelectorAll('[aria-labelledby=revenue-title] app-bar-list'),
    ].map((list) => list.querySelector('li')?.textContent?.replace(/\s+/g, ' ').trim());

    expect(byPlan).toContain(`2 afiliaciones × ${formatMoney(30000)} · 2 bonificadas`);
    expect(bySport).toContain(`3 inscripciones × ${formatMoney(5000)} · 1 bonificada`);
  });

  it('shows the revenue error inside its block', async () => {
    const el = await render(
      vi.fn().mockReturnValue(of(stats)),
      vi.fn().mockReturnValue(throwError(() => new Error('boom'))),
    );

    expect(el.querySelectorAll('app-bar-list .error').length).toBe(2);
    expect(cards(el).find((c) => c.text.includes('Socios activos'))?.text).toContain('6');
  });

  it('shows the active enrollments by sport and the categories without enrollments', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));
    const all = cards(el);
    const bars = [...el.querySelectorAll('app-bar-list')].at(-1)!;
    const rows = [...bars.querySelectorAll('li')].map((li) =>
      li.textContent?.replace(/\s+/g, ' ').trim(),
    );

    expect(all.find((c) => c.text.includes('Inscriptos activos'))?.text).toContain('6');
    expect(all.find((c) => c.text.includes('Inscriptos activos'))?.href).toBe(
      '/admin/enrollments?view=all&status=Active',
    );
    expect(all.find((c) => c.text.includes('Categorías sin inscriptos'))?.text).toContain(
      'De 2 categorías activas',
    );
    expect(rows[0]).toContain('Hockey');
    expect(rows[0]).toContain('2 pendientes de aprobar');
    expect(rows[1]).toContain('Básquet (inactivo)');

    const empty = [...el.querySelectorAll('.plain-list li')];
    expect(empty.length).toBe(1);
    expect(empty[0].textContent?.replace(/\s+/g, ' ')).toContain('Hockey · Sub 16');
    expect(empty[0].querySelector('a')?.getAttribute('href')).toBe('/admin/sports/s1');
  });

  it('says so when every active category has enrollments', async () => {
    const full = sportStats.map((sport) => ({
      ...sport,
      categories: sport.categories.map((c) => ({ ...c, activeCount: 1 })),
    }));
    const el = await render(
      vi.fn().mockReturnValue(of(stats)),
      undefined,
      vi.fn().mockReturnValue(of(full)),
    );

    expect(el.textContent).toContain('Todas las categorías activas tienen inscriptos.');
  });

  it('shows the club composition by plan, gender and age', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));
    const lists = [...el.querySelectorAll('.panels app-bar-list')];
    const rows = (list: Element) =>
      [...list.querySelectorAll('li')].map((li) => li.textContent?.replace(/\s+/g, ' ').trim());

    expect(cards(el).find((c) => c.text.includes('Menores sin cuenta'))?.text).toContain('2');
    expect(lists.length).toBe(3);
    expect(rows(lists[0])[0]).toContain('Grupo familiar');
    expect(rows(lists[0])[0]).toContain('2 afiliaciones · Grupo familiar');
    expect(lists[0].querySelector('a')?.getAttribute('href')).toBe('/admin/plans/p1');
    const labelsAndValues = (list: Element) =>
      [...list.querySelectorAll('li')].map(
        (li) =>
          `${li.querySelector('.label')?.textContent} | ${li.querySelector('.value')?.textContent}`,
      );
    expect(labelsAndValues(lists[1])).toEqual([
      'Femenino | 3 · 50 %',
      'Masculino | 2 · 33 %',
      'Sin dato | 1 · 17 %',
    ]);
    expect(labelsAndValues(lists[2]).map((r) => r.split(' | ')[0])).toEqual([
      'Hasta 10 años',
      '11 a 14 años',
      '15 a 17 años',
      '18 a 29 años',
      '30 a 49 años',
      '50 años o más',
    ]);
  });

  it('keeps the rest of the dashboard when the composition fails', async () => {
    const el = await render(
      vi.fn().mockReturnValue(of(stats)),
      undefined,
      undefined,
      vi.fn().mockReturnValue(throwError(() => new Error('boom'))),
    );

    expect(el.querySelectorAll('.panels app-bar-list .error').length).toBe(3);
    expect(cards(el).find((c) => c.text.includes('Menores sin cuenta'))?.text).toContain('—');
    expect(cards(el).find((c) => c.text.includes('Socios activos'))?.text).toContain('6');
  });

  it('hides the alerts section when there is nothing to warn about', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));

    expect(el.querySelector('app-dashboard-alerts')).toBeNull();
  });

  it('shows the alerts section when there are alerts or they failed', async () => {
    const alerts: Alerts = {
      ...noAlerts,
      categoryMismatchTotal: 1,
      categoryMismatches: [
        {
          enrollmentId: 'e1',
          membershipId: 'ms1',
          memberId: 'm1',
          firstName: 'Tomás',
          lastName: 'Socio',
          sportName: 'Hockey',
          categoryName: 'Sub 14',
          minAge: 13,
          maxAge: 14,
          nextSportAge: 15,
        },
      ],
    };
    const el = await render(
      vi.fn().mockReturnValue(of(stats)),
      undefined,
      undefined,
      undefined,
      vi.fn().mockReturnValue(of(alerts)),
    );
    expect(el.querySelector('app-dashboard-alerts')?.textContent).toContain('Tomás Socio');

    TestBed.resetTestingModule();
    const failed = await render(
      vi.fn().mockReturnValue(of(stats)),
      undefined,
      undefined,
      undefined,
      vi.fn().mockReturnValue(throwError(() => new Error('boom'))),
    );
    expect(failed.querySelector('app-dashboard-alerts .message')).not.toBeNull();
  });

  it('shows this month against the previous one and the monthly columns', async () => {
    const el = await render(vi.fn().mockReturnValue(of(stats)));
    const all = cards(el);
    const newMembers = all.find((c) => c.text.includes('Altas este mes'))!;
    const leftMembers = all.find((c) => c.text.includes('Bajas este mes'))!;
    const approval = all.find((c) => c.text.includes('Tiempo medio de aprobación'))!;

    expect(newMembers.text).toContain('5');
    expect(newMembers.text).toContain('+3 vs agosto');
    expect(newMembers.text).toContain('2 afiliaciones y 1 inscripción aprobadas');
    expect(leftMembers.text).toContain('+1 vs agosto');
    expect(approval.text).toContain('2,5 días');
    expect(approval.text).toContain('sin inscripciones');

    const charts = [...el.querySelectorAll('[aria-labelledby=trends-title] app-column-chart')];
    expect(charts.length).toBe(2);
    expect([...charts[0].querySelectorAll('.label')].map((l) => l.textContent)).toEqual([
      'ago',
      'sept',
    ]);
    expect(charts[1].querySelector('li:last-child')?.getAttribute('title')).toBe(
      'septiembre 2026: 1 baja',
    );
  });
});
