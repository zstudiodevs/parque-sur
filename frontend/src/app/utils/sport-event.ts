import { SportEvent } from '../types/sport-event.type';
import { formatMatchDate, formatTime } from './match';
import { parseUtc } from './relative-time';

/**
 * Cuándo es un evento, en la hora local: "Sábado, 3 de octubre · 15:00", con el fin si se indicó ("… a 19:00" el mismo
 * día; "… hasta el Dom 4/10 · 13:00" si termina otro día). Con `short`, el día corto ("Sáb 3/10 · 15:00").
 */
export function formatEventDate(
  event: Pick<SportEvent, 'startsAt' | 'endsAt'>,
  short = false,
): string {
  const start = formatMatchDate(event.startsAt, short);
  if (!event.endsAt) return start;
  const from = parseUtc(event.startsAt);
  const to = parseUtc(event.endsAt);
  return from.toDateString() === to.toDateString()
    ? `${start} a ${formatTime(event.endsAt)}`
    : `${start} hasta el ${formatMatchDate(event.endsAt, true)}`;
}

/** A quién va dirigido: "Todo el deporte" o "Sub 14, Primera". */
export function describeAudience(event: Pick<SportEvent, 'categories'>): string {
  return event.categories.length === 0
    ? 'Todo el deporte'
    : event.categories.map((c) => c.name).join(', ');
}

/** "12 invitados · 5 van · 7 no van (4 sin responder)". Sin respuesta cuenta como que no va. */
export function describeAttendance(
  event: Pick<SportEvent, 'invitedCount' | 'goingCount' | 'notGoingCount' | 'noResponseCount'>,
): string {
  const invited = `${event.invitedCount} ${event.invitedCount === 1 ? 'invitado' : 'invitados'}`;
  const going = `${event.goingCount} ${event.goingCount === 1 ? 'va' : 'van'}`;
  const notGoing = `${event.notGoingCount} no ${event.notGoingCount === 1 ? 'va' : 'van'}`;
  return event.noResponseCount > 0
    ? `${invited} · ${going} · ${notGoing} (${event.noResponseCount} sin responder)`
    : `${invited} · ${going} · ${notGoing}`;
}
