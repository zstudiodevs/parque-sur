import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { TrainingsService } from './trainings.service';

const api = `${environment.apiUrl}/trainings`;

describe('TrainingsService', () => {
  let service: TrainingsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(TrainingsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('reads the week and a category', () => {
    service.getMine().subscribe();
    httpMock.expectOne(`${api}/me?days=7`);

    service.getByCategory('c1').subscribe();
    httpMock.expectOne(`${api}?categoryId=c1`);
  });

  it('creates, updates and deletes a schedule', () => {
    const request = {
      dayOfWeek: 'Tuesday' as const,
      startTime: '18:00:00',
      endTime: '19:30:00',
      location: null,
    };

    service.create('c1', request).subscribe();
    const create = httpMock.expectOne(api);
    expect(create.request.body).toEqual({ ...request, categoryId: 'c1' });

    service.update('s1', request).subscribe();
    expect(httpMock.expectOne(`${api}/s1`).request.method).toBe('PUT');

    service.delete('s1').subscribe();
    expect(httpMock.expectOne(`${api}/s1`).request.method).toBe('DELETE');
  });

  it('cancels and restores a day', () => {
    service.cancel('s1', '2026-09-29', 'Lluvia').subscribe();
    expect(httpMock.expectOne(`${api}/s1/cancellations`).request.body).toEqual({
      date: '2026-09-29',
      reason: 'Lluvia',
    });

    service.restore('s1', '2026-09-29').subscribe();
    expect(httpMock.expectOne(`${api}/s1/cancellations/2026-09-29`).request.method).toBe('DELETE');
  });
});
