import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import {
  AddMinorRequest,
  Alerts,
  Membership,
  CompositionStats,
  MembershipSearch,
  MembershipStats,
  MembershipSummary,
  PagedResult,
  RevenueStats,
  Trends,
} from '../types/membership.type';

/**
 * Comunicación con /api/Memberships. Los métodos `my*` son la autogestión del usuario sobre su propia afiliación
 * (lo que pide queda pendiente); el resto es administración (Admin; lo que da de alta nace aprobado).
 */
@Injectable({
  providedIn: 'root',
})
export class MembershipsService {
  static readonly baseUrl = `${environment.apiUrl}/memberships`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = MembershipsService.baseUrl;
  private readonly meUrl = `${MembershipsService.baseUrl}/me`;

  // --- Autogestión -----------------------------------------------------------------------------

  /** La afiliación viva del usuario o la última en la que fue titular. 404 (`NoMembership`) si nunca tuvo. */
  getMine(): Observable<Membership> {
    return this.http.get<Membership>(this.meUrl);
  }

  requestMembership(planId: string): Observable<Membership> {
    return this.http.post<Membership>(this.meUrl, { planId });
  }

  withdrawMine(): Observable<Membership> {
    return this.http.post<Membership>(`${this.meUrl}/withdraw`, null);
  }

  addMyMemberWithAccount(email: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.meUrl}/members/account`, { email });
  }

  addMyMinor(request: AddMinorRequest): Observable<Membership> {
    return this.http.post<Membership>(`${this.meUrl}/members/minor`, request);
  }

  removeMyMember(memberId: string): Observable<Membership> {
    return this.http.delete<Membership>(`${this.meUrl}/members/${memberId}`);
  }

  // --- Administración --------------------------------------------------------------------------

  getStats(): Observable<MembershipStats> {
    return this.http.get<MembershipStats>(`${this.baseUrl}/stats`);
  }

  getAlerts(): Observable<Alerts> {
    return this.http.get<Alerts>(`${this.baseUrl}/stats/alerts`);
  }

  getComposition(): Observable<CompositionStats> {
    return this.http.get<CompositionStats>(`${this.baseUrl}/stats/composition`);
  }

  /** Evolución de los últimos `months` meses (el actual incluido). */
  getTrends(months = 6): Observable<Trends> {
    const params = new HttpParams().set('months', months);
    return this.http.get<Trends>(`${this.baseUrl}/stats/trends`, { params });
  }

  getRevenue(): Observable<RevenueStats> {
    return this.http.get<RevenueStats>(`${this.baseUrl}/stats/revenue`);
  }

  search(criteria: MembershipSearch = {}): Observable<PagedResult<MembershipSummary>> {
    const params = searchParams(
      criteria,
      new HttpParams().set('page', criteria.page ?? 1).set('pageSize', criteria.pageSize ?? 20),
    );
    return this.http.get<PagedResult<MembershipSummary>>(this.baseUrl, { params });
  }

  /** Las afiliaciones con los filtros del listado, todas (sin paginar), como planilla de Excel. */
  export(criteria: MembershipSearch = {}): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/export`, {
      params: searchParams(criteria),
      responseType: 'blob',
    });
  }

  get(membershipId: string): Observable<Membership> {
    return this.http.get<Membership>(`${this.baseUrl}/${membershipId}`);
  }

  /** Alta en ventanilla para el usuario con ese email: nace aprobada. */
  create(email: string, planId: string): Observable<Membership> {
    return this.http.post<Membership>(this.baseUrl, { email, planId });
  }

  /** Aprueba la solicitud y sus miembros pendientes; `planId` si se aprueba con otro plan. */
  approve(membershipId: string, planId: string | null = null): Observable<Membership> {
    return this.http.post<Membership>(`${this.baseUrl}/${membershipId}/approve`, { planId });
  }

  /** Cambia el plan de una afiliación activa o suspendida (p. ej. a uno bonificado). */
  changePlan(membershipId: string, planId: string): Observable<Membership> {
    return this.http.put<Membership>(`${this.baseUrl}/${membershipId}/plan`, { planId });
  }

  reject(membershipId: string, reason: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.baseUrl}/${membershipId}/reject`, { reason });
  }

  suspend(membershipId: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.baseUrl}/${membershipId}/suspend`, null);
  }

  reactivate(membershipId: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.baseUrl}/${membershipId}/reactivate`, null);
  }

  cancel(membershipId: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.baseUrl}/${membershipId}/cancel`, null);
  }

  addMemberWithAccount(membershipId: string, email: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.baseUrl}/${membershipId}/members/account`, { email });
  }

  addMinor(membershipId: string, request: AddMinorRequest): Observable<Membership> {
    return this.http.post<Membership>(`${this.baseUrl}/${membershipId}/members/minor`, request);
  }

  approveMember(membershipId: string, memberId: string): Observable<Membership> {
    return this.http.post<Membership>(
      `${this.baseUrl}/${membershipId}/members/${memberId}/approve`,
      null,
    );
  }

  rejectMember(membershipId: string, memberId: string): Observable<Membership> {
    return this.http.post<Membership>(
      `${this.baseUrl}/${membershipId}/members/${memberId}/reject`,
      null,
    );
  }

  removeMember(membershipId: string, memberId: string): Observable<Membership> {
    return this.http.delete<Membership>(`${this.baseUrl}/${membershipId}/members/${memberId}`);
  }
}

/** Los filtros del listado como query params (los usan el listado y la exportación). */
function searchParams(criteria: MembershipSearch, params = new HttpParams()): HttpParams {
  if (criteria.status) params = params.set('status', criteria.status);
  if (criteria.pendingMembers) params = params.set('pendingMembers', true);
  if (criteria.search?.trim()) params = params.set('search', criteria.search.trim());
  if (criteria.gender) params = params.set('gender', criteria.gender);
  if (criteria.planId) params = params.set('planId', criteria.planId);
  return params;
}
