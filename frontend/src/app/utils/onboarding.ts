import { Member, Membership } from '../types/membership.type';
import { isLivingEnrollment, isLivingMembership } from './membership';

/**
 * En qué punto del recorrido del socio está el usuario, para mostrarle un único próximo paso:
 * - `request`: no tiene afiliación viva (nunca tuvo, o la última terminó): tiene que solicitar una;
 * - `pending`: su solicitud está en revisión;
 * - `enroll`: es socio, pero ninguno de los miembros que puede inscribir tiene una inscripción viva;
 * - `done`: es socio y ya se inscribió (él o alguien de su grupo) a algún deporte;
 * - `suspended`: la afiliación está suspendida (lo explica "Mi afiliación").
 */
export type OnboardingStep = 'request' | 'pending' | 'enroll' | 'done' | 'suspended';

/**
 * Miembros a los que el usuario puede inscribir a un deporte: el titular, a cualquier miembro activo; los demás, a
 * sí mismos. Solo con la afiliación activa.
 */
export function enrollableMembers(membership: Membership | null, userId: string | null): Member[] {
  if (membership?.status !== 'Active' || !userId) return [];
  const isHolder = membership.members.some((m) => m.isHolder && m.userId === userId);
  return membership.members.filter(
    (m) => m.status === 'Active' && (isHolder || m.userId === userId),
  );
}

export function onboardingStep(
  membership: Membership | null,
  userId: string | null,
): OnboardingStep {
  if (!membership || !isLivingMembership(membership.status)) return 'request';
  if (membership.status === 'Pending') return 'pending';
  if (membership.status === 'Suspended') return 'suspended';
  const enrolled = enrollableMembers(membership, userId).some((m) =>
    m.enrollments.some((e) => isLivingEnrollment(e.status)),
  );
  return enrolled ? 'done' : 'enroll';
}
