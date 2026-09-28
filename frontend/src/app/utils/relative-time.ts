import { DATE_LOCALE, formatIsoDate } from './dates';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;

const relative = new Intl.RelativeTimeFormat(DATE_LOCALE, { numeric: 'auto' });

/**
 * Cuánto hace de un instante, en español: "recién", "hace 5 minutos", "hace 3 horas", "ayer", "hace 4 días" y,
 * desde los 7 días, la fecha (`dd/mm/aaaa`). Si el instante viene sin zona, se toma como UTC (así lo guarda la API).
 */
export function formatRelativeTime(iso: string, now: Date = new Date()): string {
  const date = parseUtc(iso);
  const elapsed = now.getTime() - date.getTime();

  if (elapsed < MINUTE) return 'recién';
  if (elapsed < HOUR) return relative.format(-Math.floor(elapsed / MINUTE), 'minute');
  if (elapsed < DAY) return relative.format(-Math.floor(elapsed / HOUR), 'hour');
  if (elapsed < 7 * DAY) return relative.format(-daysBetween(date, now), 'day');
  return formatIsoDate(toLocalIsoDate(date));
}

/** Instante ISO a `Date`; sin zona (`2026-09-27T15:00:00`) se interpreta como UTC. */
export function parseUtc(iso: string): Date {
  const hasZone = /(Z|[+-]\d{2}:?\d{2})$/i.test(iso);
  return new Date(hasZone ? iso : `${iso}Z`);
}

/** Días de calendario (locales) entre dos instantes: "ayer" es el día anterior aunque hayan pasado menos de 24 h. */
function daysBetween(from: Date, to: Date): number {
  const start = new Date(from.getFullYear(), from.getMonth(), from.getDate());
  const end = new Date(to.getFullYear(), to.getMonth(), to.getDate());
  return Math.max(1, Math.round((end.getTime() - start.getTime()) / DAY));
}

function toLocalIsoDate(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
