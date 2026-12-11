import {
  EnrollmentStatus,
  Member,
  MemberStatus,
  Membership,
  MembershipStatus,
  Plan,
  PlanKind,
} from '../types/membership.type';
import { Category } from '../types/sport.type';
import { fromIsoDate, startOfToday } from './dates';
import { formatMoney } from './money';

export const PLAN_KIND_LABELS: Record<PlanKind, string> = {
  Individual: 'Individual',
  Family: 'Grupo familiar',
};

/** "Nombre · Tipo", sin repetir cuando el plan se llama como su tipo ("Grupo familiar"). */
export function describePlan(plan: { name: string; kind: PlanKind }): string {
  const kind = PLAN_KIND_LABELS[plan.kind];
  return plan.name.toLowerCase() === kind.toLowerCase() ? plan.name : `${plan.name} · ${kind}`;
}

/**
 * Opción de un selector de planes de la oficina: "Secretaría · Individual · $ 30.000 (bonificado)". Marca los
 * bonificados (la cuota no se cobra) y los que no se ofrecen a los socios.
 */
export function planOption(plan: Plan): string {
  const fee = plan.currentFee ? ` · ${formatMoney(plan.currentFee.amount)}` : '';
  const mark = plan.isBonified ? ' (bonificado)' : plan.isPublic ? '' : ' (solo personal)';
  return `${describePlan(plan)}${fee}${mark}`;
}

/** Estilo del badge (clases de `pages/page.scss`). */
type BadgeTone = 'positive' | 'pending' | 'negative' | '';

export const MEMBERSHIP_STATUS: Record<MembershipStatus, { label: string; tone: BadgeTone }> = {
  Pending: { label: 'Pendiente', tone: 'pending' },
  Active: { label: 'Activa', tone: 'positive' },
  Suspended: { label: 'Suspendida', tone: 'negative' },
  Rejected: { label: 'Rechazada', tone: 'negative' },
  Withdrawn: { label: 'Retirada', tone: '' },
  Cancelled: { label: 'Cancelada', tone: '' },
};

export const MEMBER_STATUS: Record<MemberStatus, { label: string; tone: BadgeTone }> = {
  Pending: { label: 'Pendiente', tone: 'pending' },
  Active: { label: 'Activo', tone: 'positive' },
  Rejected: { label: 'Rechazado', tone: 'negative' },
  Removed: { label: 'Dado de baja', tone: '' },
  Ended: { label: 'Finalizado', tone: '' },
};

/** Afiliación que todavía cuenta: un usuario solo puede estar en una viva. */
export function isLivingMembership(status: MembershipStatus): boolean {
  return status === 'Pending' || status === 'Active' || status === 'Suspended';
}

export function isLivingMember(status: MemberStatus): boolean {
  return status === 'Pending' || status === 'Active';
}

export function holderOf(membership: Membership): Member {
  return membership.members.find((m) => m.isHolder)!;
}

/** Edad real (años cumplidos) a partir de una fecha yyyy-MM-dd. */
export function ageFrom(birthDate: string, today = startOfToday()): number {
  const birth = fromIsoDate(birthDate);
  let age = today.getFullYear() - birth.getFullYear();
  const hadBirthday =
    today.getMonth() > birth.getMonth() ||
    (today.getMonth() === birth.getMonth() && today.getDate() >= birth.getDate());
  if (!hadBirthday) age--;
  return age;
}

export function formatMemberNumber(memberNumber: number | null): string {
  return memberNumber === null ? '—' : `N.º ${memberNumber}`;
}

export const ENROLLMENT_STATUS: Record<EnrollmentStatus, { label: string; tone: BadgeTone }> = {
  Pending: { label: 'Pendiente', tone: 'pending' },
  Active: { label: 'Inscripto', tone: 'positive' },
  Rejected: { label: 'Rechazada', tone: 'negative' },
  Ended: { label: 'Baja', tone: '' },
  Suspended: { label: 'Suspendida', tone: 'pending' },
};

export function isLivingEnrollment(status: EnrollmentStatus): boolean {
  // Espejo de SportEnrollment.IsLiving: las suspendidas siguen reservando el deporte
  return status === 'Pending' || status === 'Active' || status === 'Suspended';
}

/** Edad deportiva: la que se cumple en el año (edad al 31/12). Espejo de `SportAge` (Sports.Contracts). */
export function sportAgeFrom(birthDate: string, year = new Date().getFullYear()): number {
  return year - fromIsoDate(birthDate).getFullYear();
}

/**
 * Motivo por el que un miembro no puede inscribirse en una categoría (mismas reglas que el backend), o null si puede.
 * La edad es la deportiva (edad al 31/12).
 */
export function categoryMismatch(
  category: Pick<Category, 'gender' | 'minAge' | 'maxAge' | 'isActive'>,
  member: Pick<Member, 'gender' | 'birthDate'>,
): string | null {
  if (!category.isActive) return 'No disponible';
  if (category.gender !== 'Mixed' && category.gender !== member.gender) {
    return category.gender === 'Male' ? 'Solo masculina' : 'Solo femenina';
  }
  const age = sportAgeFrom(member.birthDate);
  if (
    (category.minAge !== null && age < category.minAge) ||
    (category.maxAge !== null && age > category.maxAge)
  ) {
    return `No corresponde a su edad (${age})`;
  }
  return null;
}
