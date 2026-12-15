import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import {
  AssignCoachRequest,
  CoachAssignment,
  CoachDashboard,
  CoachRoster,
} from '../types/coach.type';

/**
 * Comunicación con /api/Coaches. `getMine` es el panel del entrenador de la sesión (vacío si no entrena ninguna
 * categoría); el resto es la gestión de las asignaciones (Admin).
 */
@Injectable({
  providedIn: 'root',
})
export class CoachesService {
  static readonly baseUrl = `${environment.apiUrl}/coaches`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = CoachesService.baseUrl;

  getMine(): Observable<CoachDashboard> {
    return this.http.get<CoachDashboard>(`${this.baseUrl}/me`);
  }

  /** Plantel de una categoría que entrena el usuario (403 `NotCoachOfCategory` si no la entrena hoy). */
  getMyRoster(categoryId: string): Observable<CoachRoster> {
    return this.http.get<CoachRoster>(`${this.baseUrl}/me/categories/${categoryId}/players`);
  }

  /** El plantel como planilla de Excel, con los jugadores que coinciden con `search` (nombre o número). */
  exportMyRoster(categoryId: string, search = ''): Observable<Blob> {
    let params = new HttpParams();
    if (search.trim()) params = params.set('search', search.trim());
    return this.http.get(`${this.baseUrl}/me/categories/${categoryId}/players/export`, {
      params,
      responseType: 'blob',
    });
  }

  /** Vigentes y programadas; con `includeEnded`, también las terminadas. */
  search(sportId?: string, includeEnded = false): Observable<CoachAssignment[]> {
    let params = new HttpParams().set('includeEnded', includeEnded);
    if (sportId) params = params.set('sportId', sportId);
    return this.http.get<CoachAssignment[]>(this.baseUrl, { params });
  }

  assign(request: AssignCoachRequest): Observable<CoachAssignment> {
    return this.http.post<CoachAssignment>(this.baseUrl, request);
  }

  /** Deja de entrenar la categoría desde hoy (si no había empezado, la asignación se borra). */
  end(assignmentId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${assignmentId}/end`, null);
  }
}
