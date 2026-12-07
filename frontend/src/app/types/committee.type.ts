import { CategoryGender } from './sport.type';

/** Integrante (socio) de la subcomisión de un deporte (`GET /api/Committees`). */
export interface CommitteeAssignment {
  id: string;
  memberId: string;
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
  sportId: string;
  sportName: string;
  /** yyyy-MM-dd */
  from: string;
  /** Último día (yyyy-MM-dd); null mientras sigue. */
  to: string | null;
  /** Vigente hoy (empezó y no terminó). */
  isCurrent: boolean;
}

export interface AssignCommitteeRequest {
  email: string;
  sportId: string;
  /** yyyy-MM-dd; hoy si no se indica. */
  from?: string;
}

/** Panel de la subcomisión (`GET /api/Committees/me`): sin asignaciones vigentes, `sports` viene vacío. */
export interface CommitteeDashboard {
  sports: CommitteeSport[];
}

export interface CommitteeSport {
  sportId: string;
  sportName: string;
  /** yyyy-MM-dd: desde cuándo integra la subcomisión. */
  from: string;
  activeCount: number;
  pendingCount: number;
  /** Las categorías activas del deporte. */
  categories: CommitteeCategory[];
}

export interface CommitteeCategory {
  categoryId: string;
  name: string;
  gender: CategoryGender;
  minAge: number | null;
  maxAge: number | null;
  activeCount: number;
  pendingCount: number;
}
