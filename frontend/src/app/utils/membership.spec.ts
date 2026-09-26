import { ageFrom, formatMemberNumber, isLivingMember, isLivingMembership } from './membership';

describe('membership utils', () => {
  it('computes the real age, counting the birthday', () => {
    const today = new Date(2026, 8, 26); // 26/09/2026
    expect(ageFrom('2011-09-26', today)).toBe(15);
    expect(ageFrom('2011-09-27', today)).toBe(14);
    expect(ageFrom('2008-01-01', today)).toBe(18);
  });

  it('knows which statuses are still living', () => {
    expect(['Pending', 'Active', 'Suspended'].every((s) => isLivingMembership(s as never))).toBe(true);
    expect(['Rejected', 'Withdrawn', 'Cancelled'].some((s) => isLivingMembership(s as never))).toBe(false);
    expect(isLivingMember('Pending')).toBe(true);
    expect(isLivingMember('Ended')).toBe(false);
  });

  it('formats member numbers', () => {
    expect(formatMemberNumber(42)).toBe('N.º 42');
    expect(formatMemberNumber(null)).toBe('—');
  });
});
