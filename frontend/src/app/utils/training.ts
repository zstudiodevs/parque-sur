import { DayOfWeek, TrainingSlot } from '../types/training.type';
import { fromIsoDate, toIsoDate } from './dates';

/** Días de la semana en el orden del club (lunes primero), con su nombre y el índice de `Date.getDay()`. */
export const DAYS: readonly { value: DayOfWeek; label: string; plural: string; jsDay: number }[] = [
  { value: 'Monday', label: 'Lunes', plural: 'lunes', jsDay: 1 },
  { value: 'Tuesday', label: 'Martes', plural: 'martes', jsDay: 2 },
  { value: 'Wednesday', label: 'Miércoles', plural: 'miércoles', jsDay: 3 },
  { value: 'Thursday', label: 'Jueves', plural: 'jueves', jsDay: 4 },
  { value: 'Friday', label: 'Viernes', plural: 'viernes', jsDay: 5 },
  { value: 'Saturday', label: 'Sábado', plural: 'sábados', jsDay: 6 },
  { value: 'Sunday', label: 'Domingo', plural: 'domingos', jsDay: 0 },
];

export function dayOf(value: DayOfWeek): (typeof DAYS)[number] {
  return DAYS.find((d) => d.value === value)!;
}

/** "18:00:00" → "18:00". */
export function shortTime(time: string): string {
  return time.slice(0, 5);
}

/** "18:00" → "18:00:00" (lo que espera la API para un `TimeOnly`). */
export function apiTime(time: string): string {
  return time.length === 5 ? `${time}:00` : time;
}

/** "Martes de 18:00 a 19:30". */
export function describeSlot(
  slot: Pick<TrainingSlot, 'dayOfWeek' | 'startTime' | 'endTime'>,
): string {
  return `${dayOf(slot.dayOfWeek).label} de ${shortTime(slot.startTime)} a ${shortTime(slot.endTime)}`;
}

/** "Martes 29/9" de una fecha yyyy-MM-dd. */
export function formatTrainingDay(isoDate: string): string {
  const date = fromIsoDate(isoDate);
  const day = DAYS.find((d) => d.jsDay === date.getDay())!.label;
  return `${day} ${date.getDate()}/${date.getMonth() + 1}`;
}

export interface SlotOccurrence {
  slot: TrainingSlot;
  /** yyyy-MM-dd */
  date: string;
  cancelReason: string | null;
  isCancelled: boolean;
}

/** Los días que se entrena en los próximos `days` días (desde `from`, incluido), por fecha y hora. */
export function upcomingOccurrences(
  slots: TrainingSlot[],
  days: number,
  from: Date,
): SlotOccurrence[] {
  const start = new Date(from.getFullYear(), from.getMonth(), from.getDate());
  const occurrences: SlotOccurrence[] = [];
  for (let i = 0; i < days; i++) {
    const date = new Date(start.getFullYear(), start.getMonth(), start.getDate() + i);
    const iso = toIsoDate(date);
    for (const slot of slots) {
      if (dayOf(slot.dayOfWeek).jsDay !== date.getDay()) continue;
      const cancellation = slot.cancellations.find((c) => c.date === iso);
      occurrences.push({
        slot,
        date: iso,
        isCancelled: !!cancellation,
        cancelReason: cancellation?.reason ?? null,
      });
    }
  }
  return occurrences.sort(
    (a, b) => a.date.localeCompare(b.date) || a.slot.startTime.localeCompare(b.slot.startTime),
  );
}
