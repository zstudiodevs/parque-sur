import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { SportEventsService } from './sport-events.service';

const api = `${environment.apiUrl}/sportevents`;

describe('SportEventsService', () => {
  let service: SportEventsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(SportEventsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('reads the agenda, a sport and an event', () => {
    service.getMine().subscribe();
    httpMock.expectOne(`${api}/me`);

    service.getBySport('s1', true).subscribe();
    httpMock.expectOne(`${api}?sportId=s1&includePast=true`);

    service.get('e1').subscribe();
    httpMock.expectOne(`${api}/e1`);
  });

  it('creates, updates, cancels and responds', () => {
    const details = {
      categoryIds: [],
      title: 'Torneo de verano',
      description: null,
      startsAt: '2026-10-03T18:00:00.000Z',
      endsAt: null,
      location: null,
    };

    service.create({ ...details, sportId: 's1' }).subscribe();
    const create = httpMock.expectOne(api);
    expect(create.request.method).toBe('POST');
    expect(create.request.body.sportId).toBe('s1');

    service.update('e1', details).subscribe();
    expect(httpMock.expectOne(`${api}/e1`).request.method).toBe('PUT');

    service.cancel('e1').subscribe();
    expect(httpMock.expectOne(`${api}/e1/cancel`).request.method).toBe('POST');

    service.respond('e1', 'm1', 'Declined').subscribe();
    const respond = httpMock.expectOne(`${api}/e1/responses/m1`);
    expect(respond.request.body).toEqual({ response: 'Declined' });
  });
});
