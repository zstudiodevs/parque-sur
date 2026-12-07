import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import {
  AssignCommitteeRequest,
  CommitteeAssignment,
  CommitteeDashboard,
} from '../types/committee.type';

/**
 * Comunicación con /api/Committees. `getMine` es el panel de quien integra la subcomisión de algún deporte (vacío si
 * ninguna); el resto es la gestión de los integrantes (Admin y Secretaría).
 */
@Injectable({
  providedIn: 'root',
})
export class CommitteesService {
  static readonly baseUrl = `${environment.apiUrl}/committees`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = CommitteesService.baseUrl;

  getMine(): Observable<CommitteeDashboard> {
    return this.http.get<CommitteeDashboard>(`${this.baseUrl}/me`);
  }

  /** Vigentes y programados; con `includeEnded`, también los que terminaron. */
  search(sportId?: string, includeEnded = false): Observable<CommitteeAssignment[]> {
    let params = new HttpParams().set('includeEnded', includeEnded);
    if (sportId) params = params.set('sportId', sportId);
    return this.http.get<CommitteeAssignment[]>(this.baseUrl, { params });
  }

  assign(request: AssignCommitteeRequest): Observable<CommitteeAssignment> {
    return this.http.post<CommitteeAssignment>(this.baseUrl, request);
  }

  /** Deja la subcomisión desde hoy (si no había empezado, la asignación se borra). */
  end(assignmentId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${assignmentId}/end`, null);
  }
}
