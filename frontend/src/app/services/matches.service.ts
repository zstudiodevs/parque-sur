import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import {
  CallupResponse,
  CreateMatchRequest,
  Match,
  MatchDetailsRequest,
} from '../types/match.type';

/**
 * Comunicación con /api/Matches: partidos con citación. `getMine` es la agenda del usuario; el resto lo usan el
 * entrenador de la categoría (o un Admin) para gestionar y los citados (o sus titulares) para contestar.
 */
@Injectable({
  providedIn: 'root',
})
export class MatchesService {
  static readonly baseUrl = `${environment.apiUrl}/matches`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = MatchesService.baseUrl;

  /** Próximos partidos (desde hoy) que entrena o en los que está citado el usuario o alguien de su grupo. */
  getMine(): Observable<Match[]> {
    return this.http.get<Match[]>(`${this.baseUrl}/me`);
  }

  /** Partidos de una categoría (próximos, o todos con `includePast`). */
  getByCategory(categoryId: string, includePast = false): Observable<Match[]> {
    const params = new HttpParams().set('categoryId', categoryId).set('includePast', includePast);
    return this.http.get<Match[]>(this.baseUrl, { params });
  }

  get(id: string): Observable<Match> {
    return this.http.get<Match>(`${this.baseUrl}/${id}`);
  }

  create(request: CreateMatchRequest): Observable<Match> {
    return this.http.post<Match>(this.baseUrl, request);
  }

  update(id: string, request: MatchDetailsRequest): Observable<Match> {
    return this.http.put<Match>(`${this.baseUrl}/${id}`, request);
  }

  /** La citación completa: los que no están en la lista dejan de estar citados. */
  setCallups(id: string, memberIds: string[]): Observable<Match> {
    return this.http.put<Match>(`${this.baseUrl}/${id}/callups`, { memberIds });
  }

  cancel(id: string): Observable<Match> {
    return this.http.post<Match>(`${this.baseUrl}/${id}/cancel`, null);
  }

  respond(
    id: string,
    memberId: string,
    response: Exclude<CallupResponse, 'Pending'>,
    note: string | null = null,
  ): Observable<Match> {
    return this.http.post<Match>(`${this.baseUrl}/${id}/callups/${memberId}/response`, {
      response,
      note,
    });
  }
}
