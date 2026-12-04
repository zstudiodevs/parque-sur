import { CallupResponse } from './match.type';

export type SportEventStatus = 'Scheduled' | 'Cancelled';

/**
 * Evento de un deporte (`/api/SportEvents`): torneo, encuentro, evento social, viaje… dirigido a todo el deporte
 * (`categories` vacío) o a algunas de sus categorías. Los instantes vienen en UTC. Responder es opcional: quien no
 * contestó cuenta como que no va (`notGoingCount` incluye a los que no respondieron).
 */
export interface SportEvent {
  id: string;
  sportId: string;
  sportName: string;
  categories: { id: string; name: string }[];
  title: string;
  description: string | null;
  startsAt: string;
  endsAt: string | null;
  location: string | null;
  status: SportEventStatus;
  cancelledAt: string | null;
  /** Lo puede editar y suspender (Admin o subcomisión del deporte). */
  canManage: boolean;
  invitedCount: number;
  goingCount: number;
  notGoingCount: number;
  noResponseCount: number;
  /** Quien gestiona ve a todos los invitados; los demás, solo a los suyos. Por apellido. */
  attendees: SportEventAttendee[];
}

export interface SportEventAttendee {
  memberId: string;
  firstName: string;
  lastName: string;
  categoryName: string;
  /** `Pending` = no contestó. */
  response: CallupResponse;
  respondedAt: string | null;
  /** El usuario responde por este socio: es él o alguien de su grupo (si es el titular). */
  isMine: boolean;
  /** `isMine` y el evento sigue abierto. */
  canRespond: boolean;
}

export interface SportEventDetailsRequest {
  /** Vacío = todo el deporte. */
  categoryIds: string[];
  title: string;
  description: string | null;
  /** ISO en UTC. */
  startsAt: string;
  endsAt: string | null;
  location: string | null;
}

export interface CreateSportEventRequest extends SportEventDetailsRequest {
  sportId: string;
}
