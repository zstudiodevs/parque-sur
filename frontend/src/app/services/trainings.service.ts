import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import { TrainingOccurrence, TrainingSlot, TrainingSlotRequest } from '../types/training.type';

/**
 * Comunicación con /api/Trainings: `getMine` es la semana del usuario (lo que entrena y en lo que juega su grupo); el
 * resto lo usa el entrenador de la categoría (o un Admin) para gestionar los horarios y suspender días.
 */
@Injectable({
  providedIn: 'root',
})
export class TrainingsService {
  static readonly baseUrl = `${environment.apiUrl}/trainings`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = TrainingsService.baseUrl;

  /** Entrenamientos de los próximos `days` días (desde hoy). */
  getMine(days = 7): Observable<TrainingOccurrence[]> {
    return this.http.get<TrainingOccurrence[]>(`${this.baseUrl}/me`, {
      params: new HttpParams().set('days', days),
    });
  }

  getByCategory(categoryId: string): Observable<TrainingSlot[]> {
    return this.http.get<TrainingSlot[]>(this.baseUrl, {
      params: new HttpParams().set('categoryId', categoryId),
    });
  }

  create(categoryId: string, request: TrainingSlotRequest): Observable<TrainingSlot> {
    return this.http.post<TrainingSlot>(this.baseUrl, { ...request, categoryId });
  }

  update(id: string, request: TrainingSlotRequest): Observable<TrainingSlot> {
    return this.http.put<TrainingSlot>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  /** Suspende el entrenamiento del día `date` (yyyy-MM-dd). */
  cancel(id: string, date: string, reason: string | null): Observable<TrainingSlot> {
    return this.http.post<TrainingSlot>(`${this.baseUrl}/${id}/cancellations`, { date, reason });
  }

  restore(id: string, date: string): Observable<TrainingSlot> {
    return this.http.delete<TrainingSlot>(`${this.baseUrl}/${id}/cancellations/${date}`);
  }
}
