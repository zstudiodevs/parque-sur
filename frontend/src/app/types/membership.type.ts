import { AddFeeRequest, Fee } from './fee.type';
import { CategoryGender } from './sport.type';
import { Gender } from './user.type';

/** Espejos de los enums de Members.Contracts, serializados como string. */
export type PlanKind = 'Individual' | 'Family';
export type MembershipStatus =
  'Pending' | 'Active' | 'Suspended' | 'Rejected' | 'Withdrawn' | 'Cancelled';
export type MemberStatus = 'Pending' | 'Active' | 'Rejected' | 'Removed' | 'Ended';
export type EnrollmentStatus = 'Pending' | 'Active' | 'Rejected' | 'Ended' | 'Suspended';

/** Tipo de socio con su cuota social. */
export interface Plan {
  id: string;
  name: string;
  kind: PlanKind;
  description: string | null;
  /** Se ofrece en la autogestión; los no públicos solo los asigna un Admin. */
  isPublic: boolean;
  /**
   * Bonificado (p. ej. "Secretaría"): su cuota es informativa y no se cobra; solo se cobran los aranceles que no
   * estén bonificados. Nunca es público.
   */
  isBonified: boolean;
  isActive: boolean;
  /** Cuota vigente hoy, o null si todavía no hay ninguna. */
  currentFee: Fee | null;
}

export interface CreatePlanRequest {
  name: string;
  kind: PlanKind;
  description: string | null;
  isPublic: boolean;
  /** Bonificado: no puede ser público. */
  isBonified: boolean;
}

/** El tipo no se puede cambiar después de crear el plan. */
export type UpdatePlanRequest = Omit<CreatePlanRequest, 'kind'>;

export type AddPlanFeeRequest = AddFeeRequest;

export interface Member {
  id: string;
  /** null = menor sin cuenta. */
  userId: string | null;
  /** Se asigna al aprobar al miembro. */
  memberNumber: number | null;
  status: MemberStatus;
  isHolder: boolean;
  firstName: string;
  lastName: string;
  /** Solo socios con cuenta. */
  email: string | null;
  /** Formato yyyy-MM-dd */
  birthDate: string;
  gender: Gender;
  joinedAt: string;
  /** Más recientes primero; incluye las terminadas y rechazadas. */
  enrollments: Enrollment[];
}

export interface Membership {
  id: string;
  status: MembershipStatus;
  /** `isBonified`: la cuota social no se cobra. */
  plan: { id: string; name: string; kind: PlanKind; isBonified: boolean };
  /** Cuota social vigente hoy (la del plan; informativa si el plan es bonificado). */
  currentFee: Fee | null;
  requestedAt: string;
  reviewedAt: string | null;
  rejectionReason: string | null;
  /** Titular primero. Incluye los que ya no están (Removed, Rejected, Ended). */
  members: Member[];
  /** Arancel vigente de cada inscripción activa (también de las bonificadas, con `isBonified`). */
  sportFees: EnrollmentFee[];
  /** Lo que se cobra: cuota social (salvo plan bonificado) + aranceles de las inscripciones activas no bonificadas. */
  monthlyTotal: number;
}

/** Inscripción de un miembro a un deporte, en su categoría base. */
export interface Enrollment {
  id: string;
  memberId: string;
  sportId: string;
  sportName: string;
  categoryId: string;
  categoryName: string;
  categoryGender: CategoryGender;
  status: EnrollmentStatus;
  requestedAt: string;
  reviewedAt: string | null;
  rejectionReason: string | null;
  endedAt: string | null;
  /** El club bonifica el arancel: no se cobra. */
  isBonified: boolean;
}

export interface EnrollmentFee {
  enrollmentId: string;
  memberId: string;
  sportId: string;
  sportName: string;
  /** null si el deporte no tiene arancel vigente. */
  amount: number | null;
  /** Bonificado: se informa, pero no suma a la cuota. */
  isBonified: boolean;
}

/** Fila del listado de inscripciones de administración. */
export interface EnrollmentSummary {
  id: string;
  membershipId: string;
  memberId: string;
  userId: string | null;
  memberNumber: number | null;
  memberName: string;
  sportId: string;
  sportName: string;
  categoryId: string;
  categoryName: string;
  status: EnrollmentStatus;
  requestedAt: string;
}

export interface EnrollmentSearch {
  status?: EnrollmentStatus | null;
  sportId?: string | null;
  page?: number;
  pageSize?: number;
}

/** Inscriptos vivos por categoría de un deporte. */
export interface CategoryEnrollmentCount {
  categoryId: string;
  activeCount: number;
  pendingCount: number;
}

/**
 * Inscriptos de un deporte para el panel (`GET /api/Enrollments/stats`): los deportes activos (y los inactivos con
 * inscripciones vivas), con sus categorías activas (y las inactivas con inscripciones). Más inscriptos primero.
 */
export interface SportEnrollmentStats {
  sportId: string;
  sportName: string;
  isActive: boolean;
  activeCount: number;
  pendingCount: number;
  categories: CategoryEnrollmentStats[];
}

export interface CategoryEnrollmentStats {
  categoryId: string;
  name: string;
  gender: CategoryGender;
  /** La categoría y su deporte están activos. */
  isActive: boolean;
  activeCount: number;
  pendingCount: number;
}

/**
 * Composición del club (`GET /api/Memberships/stats/composition`): socios activos por plan, género y franja de edad
 * real. `byGender`: claves `Female`, `Male` y, si hay, `Unknown`. `byAgeRange`: `0-10`, `11-14`, `15-17`,
 * `18-29`, `30-49`, `50+` (siempre, en ese orden) y, si hay, `Unknown`.
 */
export interface CompositionStats {
  activeMembers: number;
  minorsWithoutAccount: number;
  /** Más socios primero. */
  byPlan: PlanComposition[];
  byGender: CountByKey[];
  byAgeRange: CountByKey[];
}

export interface PlanComposition {
  planId: string;
  name: string;
  kind: PlanKind;
  memberships: number;
  members: number;
}

export interface CountByKey {
  key: string;
  count: number;
}

/**
 * Avisos del panel (`GET /api/Memberships/stats/alerts`). Las listas vienen recortadas: los totales dicen cuántos hay.
 */
export interface Alerts {
  /** Menores sin cuenta que cumplen 15 en los próximos 90 días o ya los cumplieron; los más urgentes primero. */
  turningFifteen: TurningFifteenAlert[];
  turningFifteenTotal: number;
  /** Año para el que se calcula la edad deportiva (el siguiente). */
  categoryYear: number;
  categoryMismatches: CategoryAgeAlert[];
  categoryMismatchTotal: number;
}

export interface TurningFifteenAlert {
  memberId: string;
  membershipId: string;
  firstName: string;
  lastName: string;
  /** yyyy-MM-dd */
  turnsFifteenOn: string;
  holderName: string | null;
  holderEmail: string | null;
}

export interface CategoryAgeAlert {
  enrollmentId: string;
  membershipId: string;
  memberId: string;
  firstName: string;
  lastName: string;
  sportName: string;
  categoryName: string;
  minAge: number | null;
  maxAge: number | null;
  nextSportAge: number;
}

/**
 * Evolución por mes (`GET /api/Memberships/stats/trends`), del más antiguo al actual (en curso). Los datos anteriores
 * a que existieran las fechas de alta y baja son aproximados.
 */
export interface Trends {
  months: MonthTrend[];
  /** Solicitud → aprobación de lo pedido por los socios en los últimos `approvalWindowDays` días; null si no hubo. */
  averageMembershipApprovalHours: number | null;
  averageEnrollmentApprovalHours: number | null;
  approvalWindowDays: number;
}

export interface MonthTrend {
  /** yyyy-MM */
  month: string;
  newMembers: number;
  leftMembers: number;
  newMemberships: number;
  newEnrollments: number;
}

/** Cifras del club para el panel de administración (`GET /api/Memberships/stats`). */
export interface MembershipStats {
  /** Miembros activos de afiliaciones activas (no cuenta las suspendidas). */
  activeMembers: number;
  activeMemberships: number;
  suspendedMemberships: number;
  pendingMemberships: number;
  /** Miembros pendientes de afiliaciones activas (los de una pendiente se aprueban con ella). */
  pendingMembers: number;
  pendingEnrollments: number;
}

/**
 * Ingreso mensual estimado (`GET /api/Memberships/stats/revenue`): suma de las cuotas de las afiliaciones activas
 * con las cuotas y aranceles vigentes hoy. No refleja pagos.
 */
export interface RevenueStats {
  planFees: number;
  sportFees: number;
  total: number;
  /** Ordenadas por subtotal (mayor primero). */
  byPlan: RevenueLine[];
  bySport: RevenueLine[];
}

export interface RevenueLine {
  /** Id del plan o del deporte. */
  id: string;
  name: string;
  /** Afiliaciones activas del plan o inscripciones activas del deporte. */
  count: number;
  unitFee: number | null;
  /** (count − bonified) × unitFee. */
  subtotal: number;
  /** Cuántas de `count` no pagan (plan bonificado o inscripciones bonificadas). */
  bonified: number;
}

/** Fila del listado de administración. */
export interface MembershipSummary {
  id: string;
  status: MembershipStatus;
  planName: string;
  planKind: PlanKind;
  holderUserId: string;
  holderName: string;
  holderEmail: string;
  /** Miembros vivos (pendientes o activos). */
  memberCount: number;
  pendingMemberCount: number;
  pendingEnrollmentCount: number;
  requestedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  total: number;
  /** Empieza en 1. */
  page: number;
  pageSize: number;
}

export interface MembershipSearch {
  status?: MembershipStatus | null;
  /** Solo las que tienen miembros pendientes de aprobación. */
  pendingMembers?: boolean;
  search?: string | null;
  /** Solo las que tienen algún miembro (no quitado ni rechazado) de ese género. */
  gender?: Gender | null;
  planId?: string | null;
  page?: number;
  pageSize?: number;
}

export interface AddMinorRequest {
  firstName: string;
  lastName: string;
  /** Formato yyyy-MM-dd */
  birthDate: string;
  gender: Gender;
}
