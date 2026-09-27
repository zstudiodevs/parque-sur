import { CategoryGender } from './sport.type';

/** Espejo del enum `CoachRole` de Members.Contracts, serializado como string. */
export type CoachRole = 'HeadCoach' | 'Assistant';

export const COACH_ROLE_LABELS: Record<CoachRole, string> = {
  HeadCoach: 'Principal',
  Assistant: 'Ayudante',
};

/** Asignación de un entrenador (socio) a una categoría (`GET /api/Coaches`). */
export interface CoachAssignment {
  id: string;
  memberId: string;
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
  sportId: string;
  sportName: string;
  categoryId: string;
  categoryName: string;
  categoryGender: CategoryGender;
  role: CoachRole;
  /** yyyy-MM-dd */
  from: string;
  /** Último día (yyyy-MM-dd); null mientras sigue. */
  to: string | null;
  /** Vigente hoy (empezó y no terminó). */
  isCurrent: boolean;
}

export interface AssignCoachRequest {
  email: string;
  categoryId: string;
  role: CoachRole;
  /** yyyy-MM-dd; hoy si no se indica. */
  from?: string;
}

/** Panel del entrenador (`GET /api/Coaches/me`): sin asignaciones vigentes, `sports` viene vacío. */
export interface CoachDashboard {
  sports: CoachSport[];
}

export interface CoachSport {
  sportId: string;
  sportName: string;
  activeCount: number;
  pendingCount: number;
  categories: CoachCategory[];
}

export interface CoachCategory {
  categoryId: string;
  name: string;
  gender: CategoryGender;
  minAge: number | null;
  maxAge: number | null;
  /** La categoría y su deporte siguen activos. */
  isActive: boolean;
  role: CoachRole;
  /** yyyy-MM-dd */
  from: string;
  activeCount: number;
  pendingCount: number;
}
