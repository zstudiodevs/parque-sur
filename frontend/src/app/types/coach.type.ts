import { CategoryGender } from './sport.type';
import { Gender } from './user.type';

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

/**
 * Plantel de una categoría que entrena el usuario (`GET /api/Coaches/me/categories/{id}/players`): inscripciones
 * activas y pendientes, activos primero y por apellido.
 */
export interface CoachRoster {
  sportId: string;
  sportName: string;
  categoryId: string;
  categoryName: string;
  categoryGender: CategoryGender;
  minAge: number | null;
  maxAge: number | null;
  /** Rol con que la entrena el usuario; null si la ve como integrante de la subcomisión del deporte. */
  role: CoachRole | null;
  /** Año con el que se calcula la edad deportiva. */
  sportAgeYear: number;
  activeCount: number;
  pendingCount: number;
  players: RosterPlayer[];
}

export interface RosterPlayer {
  memberId: string;
  enrollmentId: string;
  memberNumber: number | null;
  firstName: string;
  lastName: string;
  /** yyyy-MM-dd; null si la cuenta del jugador ya no existe. */
  birthDate: string | null;
  /** Edad al 31/12 del año actual. */
  sportAge: number | null;
  gender: Gender | null;
  status: 'Active' | 'Pending';
  /** Socio con cuenta; si no, un menor de 15 cargado por su titular. */
  hasAccount: boolean;
  email: string | null;
  /** E.164 */
  phoneNumber: string | null;
  /** Titular de la afiliación, si el jugador es menor de 18. */
  guardian: RosterContact | null;
}

export interface RosterContact {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string | null;
}
