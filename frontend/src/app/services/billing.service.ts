import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import {
  Account,
  BillingStats,
  Debtor,
  DebtorSearch,
  RegisterPaymentRequest,
} from '../types/billing.type';
import { PagedResult } from '../types/membership.type';

/**
 * Cuotas mensuales y pagos. `getMine` = el titular ve su estado de cuenta; el resto = administración (Admin). Las
 * escrituras devuelven el estado de cuenta actualizado de la afiliación.
 */
@Injectable({
  providedIn: 'root',
})
export class BillingService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/billing`;

  /** Estado de cuenta de la afiliación del usuario (403 si no es el titular, 404 si nunca tuvo). */
  getMine(): Observable<Account> {
    return this.http.get<Account>(`${this.url}/me`);
  }

  // --- Administración --------------------------------------------------------------------------

  getAccount(membershipId: string): Observable<Account> {
    return this.http.get<Account>(`${this.url}/memberships/${membershipId}`);
  }

  /** Genera a mano la cuota de un mes (`yyyy-MM`), con las cuotas vigentes hoy. */
  createCharge(membershipId: string, month: string): Observable<Account> {
    return this.http.post<Account>(`${this.url}/memberships/${membershipId}/charges`, { month });
  }

  voidCharge(chargeId: string, reason: string): Observable<Account> {
    return this.http.post<Account>(`${this.url}/charges/${chargeId}/void`, { reason });
  }

  registerPayment(membershipId: string, request: RegisterPaymentRequest): Observable<Account> {
    return this.http.post<Account>(`${this.url}/memberships/${membershipId}/payments`, request);
  }

  voidPayment(paymentId: string, reason: string): Observable<Account> {
    return this.http.post<Account>(`${this.url}/payments/${paymentId}/void`, { reason });
  }

  searchDebtors(criteria: DebtorSearch = {}): Observable<PagedResult<Debtor>> {
    const params = debtorParams(
      criteria,
      new HttpParams().set('page', criteria.page ?? 1).set('pageSize', criteria.pageSize ?? 20),
    );
    return this.http.get<PagedResult<Debtor>>(`${this.url}/debtors`, { params });
  }

  /** Los deudores con los filtros del listado, todos (sin paginar), como planilla de Excel. */
  exportDebtors(criteria: DebtorSearch = {}): Observable<Blob> {
    return this.http.get(`${this.url}/debtors/export`, {
      params: debtorParams(criteria),
      responseType: 'blob',
    });
  }

  getStats(): Observable<BillingStats> {
    return this.http.get<BillingStats>(`${this.url}/stats`);
  }
}

/** Los filtros del listado de deudores como query params (los usan el listado y la exportación). */
function debtorParams(criteria: DebtorSearch, params = new HttpParams()): HttpParams {
  params = params.set('minOverdue', criteria.minOverdue ?? 1);
  if (criteria.search) params = params.set('search', criteria.search);
  return params;
}
