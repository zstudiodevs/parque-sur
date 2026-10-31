import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environment/environment';
import { PagedResult } from '../types/membership.type';
import { AppNotification, NotificationChannels, UnreadCount } from '../types/notification.type';

export interface NotificationsQuery {
  unreadOnly?: boolean;
  page?: number;
  pageSize?: number;
}

/**
 * Comunicación con /api/Notifications: las notificaciones del usuario de la sesión. Las nuevas llegan en tiempo real
 * por el hub (ver `NotificationsStore`).
 */
@Injectable({
  providedIn: 'root',
})
export class NotificationsService {
  static readonly baseUrl = `${environment.apiUrl}/notifications`;

  private readonly http = inject(HttpClient);
  private readonly baseUrl = NotificationsService.baseUrl;

  /** Más recientes primero. */
  list(query: NotificationsQuery = {}): Observable<PagedResult<AppNotification>> {
    let params = new HttpParams();
    if (query.unreadOnly) params = params.set('unreadOnly', true);
    if (query.page) params = params.set('page', query.page);
    if (query.pageSize) params = params.set('pageSize', query.pageSize);
    return this.http.get<PagedResult<AppNotification>>(this.baseUrl, { params });
  }

  /** Por dónde salen los avisos además de la app (email, WhatsApp). */
  channels(): Observable<NotificationChannels> {
    return this.http.get<NotificationChannels>(`${this.baseUrl}/channels`);
  }

  unreadCount(): Observable<UnreadCount> {
    return this.http.get<UnreadCount>(`${this.baseUrl}/unread-count`);
  }

  markRead(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/read`, null);
  }

  markAllRead(): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/read-all`, null);
  }
}
