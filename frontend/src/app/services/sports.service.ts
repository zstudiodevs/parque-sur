import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import {
  AddSportFeeRequest,
  Category,
  SaveCategoryRequest,
  SaveSportRequest,
  Sport,
  SportFee,
} from '../types/sport.type';

/** Comunicación con los endpoints /api/Sports. Las escrituras requieren el rol Admin. */
@Injectable({
  providedIn: 'root',
})
export class SportsService {
  static readonly baseUrl = `${environment.apiUrl}/sports`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = SportsService.baseUrl;

  /** `includeInactive` solo está permitido para administradores (403 si no). */
  getSports(includeInactive = false): Observable<Sport[]> {
    const params = new HttpParams().set('includeInactive', includeInactive);
    return this.http.get<Sport[]>(this.baseUrl, { params });
  }

  /** Los administradores reciben también las categorías inactivas. */
  getSport(sportId: string): Observable<Sport> {
    return this.http.get<Sport>(`${this.baseUrl}/${sportId}`);
  }

  createSport(request: SaveSportRequest): Observable<Sport> {
    return this.http.post<Sport>(this.baseUrl, request);
  }

  updateSport(sportId: string, request: SaveSportRequest): Observable<Sport> {
    return this.http.put<Sport>(`${this.baseUrl}/${sportId}`, request);
  }

  setSportActive(sportId: string, isActive: boolean): Observable<Sport> {
    return this.http.post<Sport>(
      `${this.baseUrl}/${sportId}/${isActive ? 'activate' : 'deactivate'}`,
      null,
    );
  }

  addCategory(sportId: string, request: SaveCategoryRequest): Observable<Category> {
    return this.http.post<Category>(`${this.baseUrl}/${sportId}/categories`, request);
  }

  updateCategory(
    sportId: string,
    categoryId: string,
    request: SaveCategoryRequest,
  ): Observable<Category> {
    return this.http.put<Category>(`${this.baseUrl}/${sportId}/categories/${categoryId}`, request);
  }

  setCategoryActive(sportId: string, categoryId: string, isActive: boolean): Observable<Category> {
    const action = isActive ? 'activate' : 'deactivate';
    return this.http.post<Category>(
      `${this.baseUrl}/${sportId}/categories/${categoryId}/${action}`,
      null,
    );
  }

  /** Historial de aranceles, del más reciente al más antiguo (incluye los programados). */
  getFees(sportId: string): Observable<SportFee[]> {
    return this.http.get<SportFee[]>(`${this.baseUrl}/${sportId}/fees`);
  }

  addFee(sportId: string, request: AddSportFeeRequest): Observable<SportFee> {
    return this.http.post<SportFee>(`${this.baseUrl}/${sportId}/fees`, request);
  }

  /** Solo aranceles que todavía no empezaron. */
  removeFee(sportId: string, feeId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${sportId}/fees/${feeId}`);
  }
}
