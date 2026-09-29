import { CallupResponse, Match } from '../types/match.type';
import { DATE_LOCALE } from './dates';
import { parseUtc } from './relative-time';

export const CALLUP_RESPONSES: Record<CallupResponse, { label: string; tone: string }> = {
  Pending: { label: 'Sin responder', tone: 'pending' },
  Confirmed: { label: 'Va', tone: 'positive' },
  Declined: { label: 'No va', tone: 'negative' },
};

const LONG_DATE = new Intl.DateTimeFormat(DATE_LOCALE, {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
});
// El día corto se arma a mano: con month 'numeric', es-AR da "3-10" según la versión de ICU
const SHORT_WEEKDAY = new Intl.DateTimeFormat(DATE_LOCALE, { weekday: 'short' });

/** "15:00" en la hora local. */
export function formatTime(iso: string): string {
  const date = parseUtc(iso);
  return `${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/** "Sábado, 3 de octubre · 15:00" (o, con `short`, "Sáb 3/10 · 15:00"). */
export function formatMatchDate(iso: string, short = false): string {
  const date = parseUtc(iso);
  const day = short
    ? `${SHORT_WEEKDAY.format(date).replace('.', '')} ${date.getDate()}/${date.getMonth() + 1}`
    : LONG_DATE.format(date);
  return `${day.charAt(0).toUpperCase()}${day.slice(1)} · ${formatTime(iso)}`;
}

/** "Sub 14 vs Club Atlético". */
export function describeMatch(match: Pick<Match, 'categoryName' | 'opponent'>): string {
  return `${match.categoryName} vs ${match.opponent}`;
}

/** Fecha (día) y hora local "HH:mm" → instante ISO en UTC. */
export function toUtcIso(day: Date, time: string): string {
  const [hours, minutes] = time.split(':').map(Number);
  return new Date(day.getFullYear(), day.getMonth(), day.getDate(), hours, minutes).toISOString();
}

/** Instante ISO → día (a medianoche local) y hora local "HH:mm", para precargar un formulario. */
export function splitLocal(iso: string): { day: Date; time: string } {
  const date = parseUtc(iso);
  return {
    day: new Date(date.getFullYear(), date.getMonth(), date.getDate()),
    time: formatTime(iso),
  };
}

/** Se puede contestar o gestionar: está programado y todavía no empezó. */
export function isOpen(match: Pick<Match, 'status' | 'startsAt'>, now = new Date()): boolean {
  return match.status === 'Scheduled' && parseUtc(match.startsAt) > now;
}

function pad(n: number): string {
  return String(n).padStart(2, '0');
}
