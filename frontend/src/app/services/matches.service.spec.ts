import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { MatchesService } from './matches.service';

const api = `${environment.apiUrl}/matches`;

describe('MatchesService', () => {
  let service: MatchesService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(MatchesService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('reads the agenda, a category and a match', () => {
    service.getMine().subscribe();
    httpMock.expectOne(`${api}/me`);

    service.getByCategory('c1').subscribe();
    httpMock.expectOne(`${api}?categoryId=c1&includePast=false`);

    service.get('m1').subscribe();
    httpMock.expectOne(`${api}/m1`);
  });

  it('creates, updates, calls up and cancels', () => {
    const details = {
      startsAt: '2026-10-03T18:00:00.000Z',
      meetAt: null,
      opponent: 'Club Atlético',
      isHome: true,
      location: null,
      notes: null,
    };

    service.create({ ...details, categoryId: 'c1', calledMemberIds: ['p1'] }).subscribe();
    const create = httpMock.expectOne(api);
    expect(create.request.method).toBe('POST');
    expect(create.request.body.calledMemberIds).toEqual(['p1']);

    service.update('m1', details).subscribe();
    expect(httpMock.expectOne(`${api}/m1`).request.method).toBe('PUT');

    service.setCallups('m1', ['p1', 'p2']).subscribe();
    expect(httpMock.expectOne(`${api}/m1/callups`).request.body).toEqual({
      memberIds: ['p1', 'p2'],
    });

    service.cancel('m1').subscribe();
    expect(httpMock.expectOne(`${api}/m1/cancel`).request.method).toBe('POST');
  });

  it('responds for a called member', () => {
    service.respond('m1', 'p1', 'Declined', 'Está enferma').subscribe();

    expect(httpMock.expectOne(`${api}/m1/callups/p1/response`).request.body).toEqual({
      response: 'Declined',
      note: 'Está enferma',
    });
  });
});
