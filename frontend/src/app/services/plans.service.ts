import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import { Fee } from '../types/fee.type';
import {
  AddPlanFeeRequest,
  CreatePlanRequest,
  Plan,
  UpdatePlanRequest,
} from '../types/membership.type';

/** Comunicación con los endpoints /api/Plans. Salvo el listado público, requieren el rol Admin. */
@Injectable({
  providedIn: 'root',
})
export class PlansService {
  static readonly baseUrl = `${environment.apiUrl}/plans`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = PlansService.baseUrl;

  /** Sin `includeAll`: los que se ofrecen en la autogestión. Con él (solo Admin): todos. */
  getPlans(includeAll = false): Observable<Plan[]> {
    const params = new HttpParams().set('includeAll', includeAll);
    return this.http.get<Plan[]>(this.baseUrl, { params });
  }

  getPlan(planId: string): Observable<Plan> {
    return this.http.get<Plan>(`${this.baseUrl}/${planId}`);
  }

  createPlan(request: CreatePlanRequest): Observable<Plan> {
    return this.http.post<Plan>(this.baseUrl, request);
  }

  updatePlan(planId: string, request: UpdatePlanRequest): Observable<Plan> {
    return this.http.put<Plan>(`${this.baseUrl}/${planId}`, request);
  }

  setPlanActive(planId: string, isActive: boolean): Observable<Plan> {
    return this.http.post<Plan>(
      `${this.baseUrl}/${planId}/${isActive ? 'activate' : 'deactivate'}`,
      null,
    );
  }

  /** Historial de cuotas, de la más reciente a la más antigua (incluye las programadas). */
  getFees(planId: string): Observable<Fee[]> {
    return this.http.get<Fee[]>(`${this.baseUrl}/${planId}/fees`);
  }

  addFee(planId: string, request: AddPlanFeeRequest): Observable<Fee> {
    return this.http.post<Fee>(`${this.baseUrl}/${planId}/fees`, request);
  }

  /** Solo cuotas que todavía no empezaron. */
  removeFee(planId: string, feeId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${planId}/fees/${feeId}`);
  }
}
