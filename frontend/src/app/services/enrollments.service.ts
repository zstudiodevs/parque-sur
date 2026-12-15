import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import {
  CategoryEnrollmentCount,
  EnrollmentSearch,
  EnrollmentSummary,
  Membership,
  PagedResult,
  SportEnrollmentStats,
} from '../types/membership.type';

/**
 * Inscripciones a deportes. Viven dentro de las afiliaciones: las escrituras devuelven la afiliación actualizada.
 * `*Mine` = autogestión (quedan pendientes); el resto = administración (Admin; las altas nacen activas).
 */
@Injectable({
  providedIn: 'root',
})
export class EnrollmentsService {
  private readonly http = inject(HttpClient);
  private readonly membershipsUrl = `${environment.apiUrl}/memberships`;
  private readonly enrollmentsUrl = `${environment.apiUrl}/enrollments`;

  // --- Autogestión -----------------------------------------------------------------------------

  /** El titular inscribe a cualquier miembro de su grupo; cada socio con cuenta, a sí mismo. */
  enrollMine(memberId: string, categoryId: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.membershipsUrl}/me/members/${memberId}/enrollments`, {
      categoryId,
    });
  }

  /** Baja del deporte o retiro de la solicitud pendiente. */
  endMine(enrollmentId: string): Observable<Membership> {
    return this.http.delete<Membership>(`${this.membershipsUrl}/me/enrollments/${enrollmentId}`);
  }

  // --- Administración --------------------------------------------------------------------------

  enroll(membershipId: string, memberId: string, categoryId: string): Observable<Membership> {
    return this.http.post<Membership>(
      `${this.membershipsUrl}/${membershipId}/members/${memberId}/enrollments`,
      { categoryId },
    );
  }

  approve(membershipId: string, enrollmentId: string): Observable<Membership> {
    return this.http.post<Membership>(
      `${this.enrollmentUrl(membershipId, enrollmentId)}/approve`,
      null,
    );
  }

  reject(membershipId: string, enrollmentId: string, reason: string): Observable<Membership> {
    return this.http.post<Membership>(`${this.enrollmentUrl(membershipId, enrollmentId)}/reject`, {
      reason,
    });
  }

  changeCategory(
    membershipId: string,
    enrollmentId: string,
    categoryId: string,
  ): Observable<Membership> {
    return this.http.put<Membership>(`${this.enrollmentUrl(membershipId, enrollmentId)}/category`, {
      categoryId,
    });
  }

  end(membershipId: string, enrollmentId: string): Observable<Membership> {
    return this.http.delete<Membership>(this.enrollmentUrl(membershipId, enrollmentId));
  }

  /** El club bonifica el arancel: deja de sumar a la cuota desde la próxima que se genere. */
  bonify(membershipId: string, enrollmentId: string): Observable<Membership> {
    return this.http.post<Membership>(
      `${this.enrollmentUrl(membershipId, enrollmentId)}/bonify`,
      null,
    );
  }

  unbonify(membershipId: string, enrollmentId: string): Observable<Membership> {
    return this.http.post<Membership>(
      `${this.enrollmentUrl(membershipId, enrollmentId)}/unbonify`,
      null,
    );
  }

  search(criteria: EnrollmentSearch = {}): Observable<PagedResult<EnrollmentSummary>> {
    const params = filterParams(
      criteria,
      new HttpParams().set('page', criteria.page ?? 1).set('pageSize', criteria.pageSize ?? 20),
    );
    return this.http.get<PagedResult<EnrollmentSummary>>(this.enrollmentsUrl, { params });
  }

  /** Las inscripciones con los filtros del listado, todas (sin paginar), como planilla de Excel. */
  export(criteria: EnrollmentSearch = {}): Observable<Blob> {
    return this.http.get(`${this.enrollmentsUrl}/export`, {
      params: filterParams(criteria),
      responseType: 'blob',
    });
  }

  /** Inscriptos vivos (activos y pendientes) por categoría de un deporte. */
  counts(sportId: string): Observable<CategoryEnrollmentCount[]> {
    const params = new HttpParams().set('sportId', sportId);
    return this.http.get<CategoryEnrollmentCount[]>(`${this.enrollmentsUrl}/counts`, { params });
  }

  /** Inscriptos por deporte y categoría para el panel de administración. */
  getStats(): Observable<SportEnrollmentStats[]> {
    return this.http.get<SportEnrollmentStats[]>(`${this.enrollmentsUrl}/stats`);
  }

  private enrollmentUrl(membershipId: string, enrollmentId: string): string {
    return `${this.membershipsUrl}/${membershipId}/enrollments/${enrollmentId}`;
  }
}

/** Los filtros del listado como query params (los usan el listado y la exportación). */
function filterParams(criteria: EnrollmentSearch, params = new HttpParams()): HttpParams {
  if (criteria.status) params = params.set('status', criteria.status);
  if (criteria.sportId) params = params.set('sportId', criteria.sportId);
  return params;
}
