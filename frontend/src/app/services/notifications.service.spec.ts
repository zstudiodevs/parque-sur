import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { NotificationsService } from './notifications.service';

const api = `${environment.apiUrl}/notifications`;

describe('NotificationsService', () => {
  let service: NotificationsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(NotificationsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('lists without params by default', () => {
    service.list().subscribe();
    expect(httpMock.expectOne(api).request.method).toBe('GET');
  });

  it('lists with only the filters that are set', () => {
    service.list({ unreadOnly: true, page: 2, pageSize: 20 }).subscribe();
    httpMock.expectOne(`${api}?unreadOnly=true&page=2&pageSize=20`);

    service.list({ unreadOnly: false, page: 1 }).subscribe();
    httpMock.expectOne(`${api}?page=1`);
  });

  it('gets the unread count', () => {
    service.unreadCount().subscribe();
    httpMock.expectOne(`${api}/unread-count`);
  });

  it('marks one and all as read', () => {
    service.markRead('n1').subscribe();
    const one = httpMock.expectOne(`${api}/n1/read`);
    expect(one.request.method).toBe('POST');
    expect(one.request.body).toBeNull();

    service.markAllRead().subscribe();
    expect(httpMock.expectOne(`${api}/read-all`).request.method).toBe('POST');
  });
});
