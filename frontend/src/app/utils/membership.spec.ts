import {
  ageFrom,
  categoryMismatch,
  formatMemberNumber,
  isLivingMember,
  isLivingMembership,
  planOption,
  sportAgeFrom,
} from './membership';
import { Plan } from '../types/membership.type';

describe('membership utils', () => {
  it('computes the real age, counting the birthday', () => {
    const today = new Date(2026, 8, 26); // 26/09/2026
    expect(ageFrom('2011-09-26', today)).toBe(15);
    expect(ageFrom('2011-09-27', today)).toBe(14);
    expect(ageFrom('2008-01-01', today)).toBe(18);
  });

  it('knows which statuses are still living', () => {
    expect(['Pending', 'Active', 'Suspended'].every((s) => isLivingMembership(s as never))).toBe(
      true,
    );
    expect(['Rejected', 'Withdrawn', 'Cancelled'].some((s) => isLivingMembership(s as never))).toBe(
      false,
    );
    expect(isLivingMember('Pending')).toBe(true);
    expect(isLivingMember('Ended')).toBe(false);
  });

  it('computes the sport age as the age turned this year', () => {
    expect(sportAgeFrom('2016-12-31', 2026)).toBe(10);
    expect(sportAgeFrom('2016-01-01', 2026)).toBe(10);
  });

  it('checks gender, age and availability of a category like the backend', () => {
    const year = new Date().getFullYear();
    const boy9 = { gender: 'Male' as const, birthDate: `${year - 9}-12-31` };
    const category = (overrides = {}) => ({
      gender: 'Mixed' as const,
      minAge: 5,
      maxAge: 10,
      isActive: true,
      ...overrides,
    });

    expect(categoryMismatch(category(), boy9)).toBeNull();
    expect(categoryMismatch(category({ gender: 'Female' }), boy9)).toBe('Solo femenina');
    expect(categoryMismatch(category({ minAge: 10 }), boy9)).toBe('No corresponde a su edad (9)');
    expect(categoryMismatch(category({ isActive: false }), boy9)).toBe('No disponible');
    expect(
      categoryMismatch(category({ minAge: null, maxAge: null, gender: 'Male' }), boy9),
    ).toBeNull();
  });

  it('formats member numbers', () => {
    expect(formatMemberNumber(42)).toBe('N.º 42');
    expect(formatMemberNumber(null)).toBe('—');
  });

  it('labels the plans of the office selectors, marking bonified and staff-only ones', () => {
    const plan: Plan = {
      id: 'p',
      name: 'Grupo familiar',
      kind: 'Family',
      description: null,
      isPublic: true,
      isBonified: false,
      isActive: true,
      currentFee: { id: 'f', amount: 35000, validFrom: '2026-01-01' },
    };
    const label = (overrides: Partial<Plan>) =>
      planOption({ ...plan, ...overrides }).replace(/\s/g, ' ');

    expect(label({})).toBe('Grupo familiar · $ 35.000');
    expect(
      label({ name: 'Secretaría', kind: 'Individual', isPublic: false, isBonified: true }),
    ).toBe('Secretaría · Individual · $ 35.000 (bonificado)');
    expect(label({ name: 'Personal', isPublic: false, currentFee: null })).toBe(
      'Personal · Grupo familiar (solo personal)',
    );
  });
});
