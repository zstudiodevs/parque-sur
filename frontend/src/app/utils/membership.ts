import { Member, MemberStatus, Membership, MembershipStatus, PlanKind } from '../types/membership.type';
import { fromIsoDate, startOfToday } from './dates';

export const PLAN_KIND_LABELS: Record<PlanKind, string> = {
  Individual: 'Individual',
  Family: 'Grupo familiar',
};

/** "Nombre · Tipo", sin repetir cuando el plan se llama como su tipo ("Grupo familiar"). */
export function describePlan(plan: { name: string; kind: PlanKind }): string {
  const kind = PLAN_KIND_LABELS[plan.kind];
  return plan.name.toLowerCase() === kind.toLowerCase() ? plan.name : `${plan.name} · ${kind}`;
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
