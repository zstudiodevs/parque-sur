import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { CommitteesService } from './committees.service';

const api = `${environment.apiUrl}/committees`;

describe('CommitteesService', () => {
  let service: CommitteesService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CommitteesService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it("gets the signed-in member's committee dashboard", () => {
    service.getMine().subscribe();
    expect(httpMock.expectOne(`${api}/me`).request.method).toBe('GET');
  });

  it('searches members with only the filters that are set', () => {
    service.search().subscribe();
    httpMock.expectOne(`${api}?includeEnded=false`);

    service.search('s1', true).subscribe();
    httpMock.expectOne(`${api}?includeEnded=true&sportId=s1`);
  });

  it('assigns and ends a committee member', () => {
    const request = { email: 'ana@parquesur.test', sportId: 's1' };
    service.assign(request).subscribe();
    const assign = httpMock.expectOne(api);
    expect(assign.request.method).toBe('POST');
    expect(assign.request.body).toEqual(request);

    service.end('a1').subscribe();
    expect(httpMock.expectOne(`${api}/a1/end`).request.method).toBe('POST');
  });
});
