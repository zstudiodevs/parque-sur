import {
  testEnrollment,
  testMember,
  testMembership,
} from '../components/membership/membership.testing';
import { enrollableMembers, onboardingStep } from './onboarding';

const holder = testMember({ id: 'h', userId: 'u1', isHolder: true });
const partner = testMember({ id: 'p', userId: 'u2', isHolder: false, firstName: 'Juan' });
const minor = testMember({ id: 'k', userId: null, isHolder: false, firstName: 'Lucía' });
const family = (members = [holder, partner, minor]) =>
  testMembership({
    plan: { id: 'fam', name: 'Familiar', kind: 'Family', isBonified: false },
    members,
  });

describe('onboardingStep', () => {
  it('asks to request a membership when the user never had one', () => {
    expect(onboardingStep(null, 'u1')).toBe('request');
  });

  it.each(['Rejected', 'Withdrawn', 'Cancelled'] as const)(
    'asks to request again after a %s membership',
    (status) => {
      expect(onboardingStep(testMembership({ status }), 'u1')).toBe('request');
    },
  );

  it('waits while the request is pending', () => {
    expect(onboardingStep(testMembership({ status: 'Pending' }), 'u1')).toBe('pending');
  });

  it('reports a suspended membership', () => {
    expect(onboardingStep(testMembership({ status: 'Suspended' }), 'u1')).toBe('suspended');
  });

  it('asks an active member without enrollments to enroll', () => {
    expect(onboardingStep(testMembership(), 'u1')).toBe('enroll');
  });

  it('is done once the member has a living enrollment', () => {
    const enrolled = (status: 'Pending' | 'Active' | 'Suspended' | 'Ended' | 'Rejected') =>
      testMembership({ members: [testMember({ enrollments: [testEnrollment({ status })] })] });
    expect(onboardingStep(enrolled('Pending'), 'u1')).toBe('done');
    expect(onboardingStep(enrolled('Active'), 'u1')).toBe('done');
    expect(onboardingStep(enrolled('Ended'), 'u1')).toBe('enroll');
    expect(onboardingStep(enrolled('Rejected'), 'u1')).toBe('enroll');
  });

  it('counts any group enrollment for the holder', () => {
    const withMinor = family([holder, partner, { ...minor, enrollments: [testEnrollment()] }]);
    expect(onboardingStep(withMinor, 'u1')).toBe('done');
  });

  it('counts only their own enrollments for other members', () => {
    const withHolder = family([{ ...holder, enrollments: [testEnrollment()] }, partner, minor]);
    expect(onboardingStep(withHolder, 'u2')).toBe('enroll');
  });
});

describe('enrollableMembers', () => {
  it('gives the holder every active member and the rest only themselves', () => {
    const membership = family([holder, partner, minor, testMember({ id: 'x', status: 'Pending' })]);
    expect(enrollableMembers(membership, 'u1').map((m) => m.id)).toEqual(['h', 'p', 'k']);
    expect(enrollableMembers(membership, 'u2').map((m) => m.id)).toEqual(['p']);
  });

  it('gives nobody unless the membership is active', () => {
    expect(enrollableMembers({ ...family(), status: 'Pending' }, 'u1')).toEqual([]);
    expect(enrollableMembers(null, 'u1')).toEqual([]);
  });
});
