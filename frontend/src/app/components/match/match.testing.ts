import { Callup, Match } from '../../types/match.type';

// Datos de prueba de partidos para los specs (sin dependencias de test: lo compila también la app).

export const callup = (overrides: Partial<Callup> = {}): Callup => ({
  memberId: 'p1',
  firstName: 'Juana',
  lastName: 'Pérez',
  response: 'Pending',
  respondedAt: null,
  note: null,
  isMine: false,
  canRespond: false,
  ...overrides,
});

export const match = (overrides: Partial<Match> = {}): Match => ({
  id: 'm1',
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Sub 14',
  categoryGender: 'Female',
  startsAt: new Date(2026, 9, 3, 15, 0).toISOString(),
  meetAt: new Date(2026, 9, 3, 14, 0).toISOString(),
  opponent: 'Club Atlético',
  isHome: true,
  location: 'Cancha 1',
  notes: null,
  status: 'Scheduled',
  cancelledAt: null,
  canManage: false,
  confirmedCount: 0,
  declinedCount: 0,
  pendingCount: 1,
  callups: [callup()],
  ...overrides,
});
