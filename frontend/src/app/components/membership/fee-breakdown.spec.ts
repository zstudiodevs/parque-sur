import { TestBed } from '@angular/core/testing';
import { Member, Membership } from '../../types/membership.type';
import { FeeBreakdown } from './fee-breakdown';

const member = (id: string, firstName: string): Member => ({
  id,
  userId: null,
  memberNumber: null,
  status: 'Active',
  isHolder: false,
  firstName,
  lastName: 'Pérez',
  email: null,
  birthDate: '2015-01-01',
  gender: 'Female',
  joinedAt: '2026-01-01T00:00:00Z',
  enrollments: [],
});

const membership = (overrides: Partial<Membership> = {}): Membership => ({
  id: 'ms1',
  status: 'Active',
  plan: { id: 'fam', name: 'Familia', kind: 'Family', isBonified: false },
  currentFee: { id: 'f1', amount: 35000, validFrom: '2026-01-01' },
  requestedAt: '2026-01-01T00:00:00Z',
  reviewedAt: null,
  rejectionReason: null,
  members: [member('m1', 'Ana'), member('m2', 'Lucía')],
  sportFees: [
    {
      enrollmentId: 'e1',
      memberId: 'm2',
      sportId: 's1',
      sportName: 'Hockey',
      amount: 15000,
      isBonified: false,
    },
    {
      enrollmentId: 'e2',
      memberId: 'm1',
      sportId: 's2',
      sportName: 'Básquet',
      amount: null,
      isBonified: false,
    },
  ],
  monthlyTotal: 50000,
  ...overrides,
});

async function render(value: Membership) {
  await TestBed.configureTestingModule({ imports: [FeeBreakdown] }).compileComponents();
  const fixture = TestBed.createComponent(FeeBreakdown);
  fixture.componentRef.setInput('membership', value);
  await fixture.whenStable();
  return [...(fixture.nativeElement as HTMLElement).querySelectorAll('dl > div')].map((row) =>
    [row.querySelector('dt')!.textContent!.trim(), row.querySelector('dd')!.textContent!.trim()]
      .join(' = ')
      .replace(/\s/g, ' '),
  );
}

describe('FeeBreakdown', () => {
  it('adds the plan fee and the fee of each sport to the total', async () => {
    expect(await render(membership())).toEqual([
      'Cuota social · Familia · Grupo familiar = $ 35.000',
      'Hockey · Lucía = $ 15.000',
      'Básquet · Ana = Sin arancel',
      'Total mensual = $ 50.000',
    ]);
  });

  it('strikes through what is bonified and leaves it out of the total', async () => {
    const rows = await render(
      membership({
        plan: { id: 'sec', name: 'Secretaría', kind: 'Individual', isBonified: true },
        currentFee: { id: 'f2', amount: 30000, validFrom: '2026-01-01' },
        sportFees: [
          {
            enrollmentId: 'e1',
            memberId: 'm1',
            sportId: 's1',
            sportName: 'Hockey',
            amount: 5000,
            isBonified: false,
          },
          {
            enrollmentId: 'e2',
            memberId: 'm1',
            sportId: 's2',
            sportName: 'Tenis',
            amount: 3000,
            isBonified: true,
          },
        ],
        monthlyTotal: 5000,
      }),
    );

    expect(rows).toEqual([
      'Cuota social · Secretaría · Individual = Bonificada$ 30.000',
      'Hockey · Ana = $ 5.000',
      'Tenis · Ana = Bonificado$ 3.000',
      'Total mensual = $ 5.000',
    ]);
    const struck = [...document.querySelectorAll('.bonified s')].map((s) => s.textContent?.trim());
    expect(struck.map((t) => t?.replace(/\s/g, ' '))).toEqual(['$ 30.000', '$ 3.000']);
  });

  it('says when the plan has no fee', async () => {
    const rows = await render(membership({ currentFee: null, sportFees: [], monthlyTotal: 0 }));

    expect(rows).toEqual([
      'Cuota social · Familia · Grupo familiar = Sin cuota',
      'Total mensual = $ 0',
    ]);
  });
});
