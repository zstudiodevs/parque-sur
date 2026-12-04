import { SportEvent, SportEventAttendee } from '../../types/sport-event.type';

// Datos de prueba de eventos para los specs (sin dependencias de test: lo compila también la app).

export const attendee = (overrides: Partial<SportEventAttendee> = {}): SportEventAttendee => ({
  memberId: 'p1',
  firstName: 'Juana',
  lastName: 'Pérez',
  categoryName: 'Sub 14',
  response: 'Pending',
  respondedAt: null,
  isMine: false,
  canRespond: false,
  ...overrides,
});

export const sportEvent = (overrides: Partial<SportEvent> = {}): SportEvent => ({
  id: 'e1',
  sportId: 's1',
  sportName: 'Hockey',
  categories: [],
  title: 'Torneo de verano',
  description: null,
  startsAt: new Date(2026, 9, 3, 15, 0).toISOString(),
  endsAt: null,
  location: 'Club Náutico',
  status: 'Scheduled',
  cancelledAt: null,
  canManage: false,
  invitedCount: 1,
  goingCount: 0,
  notGoingCount: 1,
  noResponseCount: 1,
  attendees: [attendee()],
  ...overrides,
});
