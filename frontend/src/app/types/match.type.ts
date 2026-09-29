import { CategoryGender } from './sport.type';

export type MatchStatus = 'Scheduled' | 'Cancelled';
export type CallupResponse = 'Pending' | 'Confirmed' | 'Declined';

/**
 * Partido de una categoría con su citación (`/api/Matches`). Los instantes vienen en UTC (con `Z`) y se muestran en la
 * hora local del navegador. `canManage`: el usuario lo puede editar, citar y suspender (entrena la categoría o es Admin).
 */
export interface Match {
  id: string;
  sportId: string;
  sportName: string;
  categoryId: string;
  categoryName: string;
  categoryGender: CategoryGender;
  startsAt: string;
  /** Horario de presentación, si se indicó. */
  meetAt: string | null;
  opponent: string;
  /** Local (true) o visitante. */
  isHome: boolean;
  location: string | null;
  notes: string | null;
  status: MatchStatus;
  cancelledAt: string | null;
  canManage: boolean;
  confirmedCount: number;
  declinedCount: number;
  pendingCount: number;
  /** Por apellido. */
  callups: Callup[];
}

export interface Callup {
  memberId: string;
  firstName: string;
  lastName: string;
  response: CallupResponse;
  respondedAt: string | null;
  note: string | null;
  /** El usuario responde por este citado: es él o alguien de su grupo (si es el titular). */
  isMine: boolean;
  /** `isMine` y el partido sigue abierto (programado y sin empezar). */
  canRespond: boolean;
}

export interface MatchDetailsRequest {
  /** ISO en UTC. */
  startsAt: string;
  meetAt: string | null;
  opponent: string;
  isHome: boolean;
  location: string | null;
  notes: string | null;
}

export interface CreateMatchRequest extends MatchDetailsRequest {
  categoryId: string;
  calledMemberIds: string[];
}
