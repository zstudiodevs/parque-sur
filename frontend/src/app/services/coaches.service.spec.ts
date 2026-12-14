import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { CoachesService } from './coaches.service';

const api = `${environment.apiUrl}/coaches`;

describe('CoachesService', () => {
  let service: CoachesService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CoachesService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it("gets the signed-in coach's dashboard", () => {
    service.getMine().subscribe();
    expect(httpMock.expectOne(`${api}/me`).request.method).toBe('GET');
  });

  it("gets the roster of one of the coach's categories", () => {
    service.getMyRoster('c1').subscribe();
    expect(httpMock.expectOne(`${api}/me/categories/c1/players`).request.method).toBe('GET');
  });

  it('exports the roster with the search', () => {
    service.exportMyRoster('c1', ' lucía ').subscribe();
    const exported = httpMock.expectOne(
      `${api}/me/categories/c1/players/export?search=${encodeURIComponent('lucía')}`,
    );
    expect(exported.request.responseType).toBe('blob');

    service.exportMyRoster('c1').subscribe();
    httpMock.expectOne(`${api}/me/categories/c1/players/export`);
  });

  it('searches assignments with only the filters that are set', () => {
    service.search().subscribe();
    httpMock.expectOne(`${api}?includeEnded=false`);

    service.search('s1', true).subscribe();
    httpMock.expectOne(`${api}?includeEnded=true&sportId=s1`);
  });

  it('assigns and ends a coach', () => {
    const request = { email: 'ana@parquesur.test', categoryId: 'c1', role: 'HeadCoach' as const };
    service.assign(request).subscribe();
    const assign = httpMock.expectOne(api);
    expect(assign.request.method).toBe('POST');
    expect(assign.request.body).toEqual(request);

    service.end('a1').subscribe();
    expect(httpMock.expectOne(`${api}/a1/end`).request.method).toBe('POST');
  });
});
