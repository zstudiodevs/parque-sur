import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environment/environment';
import { AuthStore } from '../stores/auth.store';
import { UpdateProfileRequest, User } from '../types/user.type';

/** Comunicación con /api/Users. El perfil actualizado se vuelca en AuthStore. */
@Injectable({
  providedIn: 'root',
})
export class UsersService {
  static readonly baseUrl = `${environment.apiUrl}/users`;

  private readonly http = inject(HttpClient);
  private readonly store = inject(AuthStore);

  updateProfile(request: UpdateProfileRequest): Observable<User> {
    return this.http
      .put<User>(`${UsersService.baseUrl}/me`, request)
      .pipe(tap((user) => this.store.setUser(user)));
  }

  /** Acepta o retira el consentimiento para recibir avisos por WhatsApp. */
  setWhatsAppConsent(consent: boolean): Observable<User> {
    return this.http
      .put<User>(`${UsersService.baseUrl}/me/whatsapp-consent`, { consent })
      .pipe(tap((user) => this.store.setUser(user)));
  }
}
