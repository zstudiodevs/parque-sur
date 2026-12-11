// Datos de prueba de afiliaciones y deportes (no es un .spec.ts para poder importarlo desde varios specs).
import { Enrollment, Member, Membership } from '../../types/membership.type';
import { Sport } from '../../types/sport.type';

export const testEnrollment = (overrides: Partial<Enrollment> = {}): Enrollment => ({
  id: 'e1',
  memberId: 'm1',
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Primera',
  categoryGender: 'Female',
  status: 'Active',
  requestedAt: '2026-09-20T10:00:00Z',
  reviewedAt: null,
  endedAt: null,
  isBonified: false,
  rejectionReason: null,
  ...overrides,
});

export const testMember = (overrides: Partial<Member> = {}): Member => ({
  id: 'm1',
  userId: 'u1',
  memberNumber: 101,
  status: 'Active',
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

export const testMembership = (overrides: Partial<Membership> = {}): Membership => ({
  id: 'ms1',
  status: 'Active',
  plan: { id: 'ind', name: 'Individual', kind: 'Individual', isBonified: false },
  currentFee: { id: 'f1', amount: 20000, validFrom: '2026-01-01' },
  requestedAt: '2026-09-20T10:00:00Z',
  reviewedAt: '2026-09-21T10:00:00Z',
  rejectionReason: null,
  members: [testMember()],
  sportFees: [],
  monthlyTotal: 20000,
  ...overrides,
});

export const testSport = (overrides: Partial<Sport> = {}): Sport => ({
  id: 's1',
  name: 'Hockey',
  isActive: true,
  currentFee: { id: 'sf1', amount: 15000, validFrom: '2026-01-01' },
  categories: [
    { id: 'c1', name: 'Primera', gender: 'Female', minAge: 18, maxAge: null, isActive: true },
    { id: 'c2', name: 'Sub 10', gender: 'Mixed', minAge: null, maxAge: 10, isActive: true },
    { id: 'c3', name: 'Veteranas', gender: 'Female', minAge: 35, maxAge: null, isActive: false },
  ],
  ...overrides,
});
