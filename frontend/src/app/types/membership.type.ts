import { AddFeeRequest, Fee } from './fee.type';
import { CategoryGender } from './sport.type';
import { Gender } from './user.type';

/** Espejos de los enums de Members.Contracts, serializados como string. */
export type PlanKind = 'Individual' | 'Family';
export type MembershipStatus =
  'Pending' | 'Active' | 'Suspended' | 'Rejected' | 'Withdrawn' | 'Cancelled';
export type MemberStatus = 'Pending' | 'Active' | 'Rejected' | 'Removed' | 'Ended';
export type EnrollmentStatus = 'Pending' | 'Active' | 'Rejected' | 'Ended';

/** Tipo de socio con su cuota social. */
export interface Plan {
  id: string;
  name: string;
  kind: PlanKind;
  description: string | null;
  /** Se ofrece en la autogestión; los no públicos solo los asigna un Admin. */
  isPublic: boolean;
  isActive: boolean;
  /** Cuota vigente hoy, o null si todavía no hay ninguna. */
  currentFee: Fee | null;
}

export interface CreatePlanRequest {
  name: string;
  kind: PlanKind;
  description: string | null;
  isPublic: boolean;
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
  plan: { id: string; name: string; kind: PlanKind };
  /** Cuota social vigente hoy (la del plan). */
  currentFee: Fee | null;
  requestedAt: string;
  reviewedAt: string | null;
  rejectionReason: string | null;
  /** Titular primero. Incluye los que ya no están (Removed, Rejected, Ended). */
  members: Member[];
  /** Arancel vigente de cada inscripción activa. */
  sportFees: EnrollmentFee[];
  /** Cuota social + aranceles de las inscripciones activas. */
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
}

export interface EnrollmentFee {
  enrollmentId: string;
  memberId: string;
  sportId: string;
  sportName: string;
  /** null si el deporte no tiene arancel vigente. */
  amount: number | null;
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
