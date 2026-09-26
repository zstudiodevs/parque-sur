import { AddFeeRequest, Fee } from './fee.type';
import { Gender } from './user.type';

/** Espejos de los enums de Members.Contracts, serializados como string. */
export type PlanKind = 'Individual' | 'Family';
export type MembershipStatus = 'Pending' | 'Active' | 'Suspended' | 'Rejected' | 'Withdrawn' | 'Cancelled';
export type MemberStatus = 'Pending' | 'Active' | 'Rejected' | 'Removed' | 'Ended';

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
}

export interface Membership {
  id: string;
  status: MembershipStatus;
  plan: { id: string; name: string; kind: PlanKind };
  /** Cuota mensual vigente hoy (la del plan). */
  currentFee: Fee | null;
  requestedAt: string;
  reviewedAt: string | null;
  rejectionReason: string | null;
  /** Titular primero. Incluye los que ya no están (Removed, Rejected, Ended). */
  members: Member[];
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
