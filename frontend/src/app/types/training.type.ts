import { CategoryGender } from './sport.type';

/** Espejo de `System.DayOfWeek`, serializado como string. */
export type DayOfWeek =
  'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday' | 'Sunday';

/**
 * Horario fijo de entrenamiento de una categoría (`/api/Trainings`). Las horas son del club ("HH:mm:ss");
 * `cancellations`: los días suspendidos de hoy en adelante.
 */
export interface TrainingSlot {
  id: string;
  sportId: string;
  sportName: string;
  categoryId: string;
  categoryName: string;
  categoryGender: CategoryGender;
  dayOfWeek: DayOfWeek;
  startTime: string;
  endTime: string;
  location: string | null;
  cancellations: TrainingCancellation[];
}

export interface TrainingCancellation {
  /** yyyy-MM-dd */
  date: string;
  reason: string | null;
}

/** Un entrenamiento concreto (`GET /api/Trainings/me`). */
export interface TrainingOccurrence {
  slotId: string;
  sportId: string;
  sportName: string;
  categoryId: string;
  categoryName: string;
  categoryGender: CategoryGender;
  /** yyyy-MM-dd */
  date: string;
  startTime: string;
  endTime: string;
  location: string | null;
  isCancelled: boolean;
  cancelReason: string | null;
  /** Lo puede suspender (entrena la categoría o es Admin). */
  canManage: boolean;
  /** Quiénes de su grupo entrenan ahí. */
  players: string[];
}

export interface TrainingSlotRequest {
  dayOfWeek: DayOfWeek;
  /** "HH:mm:ss" */
  startTime: string;
  endTime: string;
  location: string | null;
}
