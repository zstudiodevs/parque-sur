import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import { CallupResponse } from '../types/match.type';
import {
  CreateSportEventRequest,
  SportEvent,
  SportEventDetailsRequest,
} from '../types/sport-event.type';

/**
 * Comunicación con /api/SportEvents: eventos de los deportes. `getMine` es la agenda del usuario; los gestionan los
 * Admin y la subcomisión del deporte, y los invitados (o sus titulares) contestan si van.
 */
@Injectable({
  providedIn: 'root',
})
export class SportEventsService {
  static readonly baseUrl = `${environment.apiUrl}/sportevents`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = SportEventsService.baseUrl;

  /** Próximos eventos (desde hoy) de su subcomisión y los dirigidos al usuario o a su grupo. */
  getMine(): Observable<SportEvent[]> {
    return this.http.get<SportEvent[]>(`${this.baseUrl}/me`);
  }

  /** Eventos de un deporte (próximos, o todos con `includePast`). */
  getBySport(sportId: string, includePast = false): Observable<SportEvent[]> {
    const params = new HttpParams().set('sportId', sportId).set('includePast', includePast);
    return this.http.get<SportEvent[]>(this.baseUrl, { params });
  }

  get(id: string): Observable<SportEvent> {
    return this.http.get<SportEvent>(`${this.baseUrl}/${id}`);
  }

  create(request: CreateSportEventRequest): Observable<SportEvent> {
    return this.http.post<SportEvent>(this.baseUrl, request);
  }

  update(id: string, request: SportEventDetailsRequest): Observable<SportEvent> {
    return this.http.put<SportEvent>(`${this.baseUrl}/${id}`, request);
  }

  cancel(id: string): Observable<SportEvent> {
    return this.http.post<SportEvent>(`${this.baseUrl}/${id}/cancel`, null);
  }

  respond(
    id: string,
    memberId: string,
    response: Exclude<CallupResponse, 'Pending'>,
  ): Observable<SportEvent> {
    return this.http.post<SportEvent>(`${this.baseUrl}/${id}/responses/${memberId}`, {
      response,
    });
  }
}
