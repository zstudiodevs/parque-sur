import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import { Role } from '../types/auth.type';
import { AssignStaffRoleRequest, StaffMember } from '../types/staff.type';

/** Comunicación con /api/Staff: quién tiene los roles de administración (solo Admin). */
@Injectable({
  providedIn: 'root',
})
export class StaffService {
  static readonly baseUrl = `${environment.apiUrl}/staff`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = StaffService.baseUrl;

  getStaff(): Observable<StaffMember[]> {
    return this.http.get<StaffMember[]>(this.baseUrl);
  }

  assign(request: AssignStaffRoleRequest): Observable<StaffMember> {
    return this.http.post<StaffMember>(this.baseUrl, request);
  }

  remove(userId: string, role: Role): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${userId}/roles/${role}`);
  }
}
