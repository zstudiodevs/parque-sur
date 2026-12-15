import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { EnrollmentsService } from './enrollments.service';

const api = environment.apiUrl;

describe('EnrollmentsService', () => {
  let service: EnrollmentsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(EnrollmentsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('enrolls and ends the own enrollments under /me', () => {
    service.enrollMine('m1', 'c1').subscribe();
    const enroll = httpMock.expectOne(`${api}/memberships/me/members/m1/enrollments`);
    expect(enroll.request.method).toBe('POST');
    expect(enroll.request.body).toEqual({ categoryId: 'c1' });

    service.endMine('e1').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/me/enrollments/e1`).request.method).toBe(
      'DELETE',
    );
  });

  it('manages enrollments of any membership as admin', () => {
    service.enroll('ms1', 'm1', 'c1').subscribe();
    expect(
      httpMock.expectOne(`${api}/memberships/ms1/members/m1/enrollments`).request.body,
    ).toEqual({
      categoryId: 'c1',
    });

    service.approve('ms1', 'e1').subscribe();
    httpMock.expectOne(`${api}/memberships/ms1/enrollments/e1/approve`);

    service.reject('ms1', 'e1', 'Sin cupo').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/ms1/enrollments/e1/reject`).request.body).toEqual(
      {
        reason: 'Sin cupo',
      },
    );

    service.changeCategory('ms1', 'e1', 'c2').subscribe();
    const change = httpMock.expectOne(`${api}/memberships/ms1/enrollments/e1/category`);
    expect(change.request.method).toBe('PUT');
    expect(change.request.body).toEqual({ categoryId: 'c2' });

    service.end('ms1', 'e1').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/ms1/enrollments/e1`).request.method).toBe(
      'DELETE',
    );

    service.bonify('ms1', 'e1').subscribe();
    const bonify = httpMock.expectOne(`${api}/memberships/ms1/enrollments/e1/bonify`);
    expect([bonify.request.method, bonify.request.body]).toEqual(['POST', null]);

    service.unbonify('ms1', 'e1').subscribe();
    const unbonify = httpMock.expectOne(`${api}/memberships/ms1/enrollments/e1/unbonify`);
    expect([unbonify.request.method, unbonify.request.body]).toEqual(['POST', null]);
  });

  it('searches and counts with only the filters that are set', () => {
    service.search().subscribe();
    httpMock.expectOne(`${api}/enrollments?page=1&pageSize=20`);

    service.search({ status: 'Pending', sportId: 's1', page: 2 }).subscribe();
    httpMock.expectOne(`${api}/enrollments?page=2&pageSize=20&status=Pending&sportId=s1`);

    service.export({ status: 'Active', sportId: 's1', page: 4 }).subscribe();
    const exported = httpMock.expectOne(`${api}/enrollments/export?status=Active&sportId=s1`);
    expect(exported.request.responseType).toBe('blob');

    service.counts('s1').subscribe();
    httpMock.expectOne(`${api}/enrollments/counts?sportId=s1`);

    service.getStats().subscribe();
    expect(httpMock.expectOne(`${api}/enrollments/stats`).request.method).toBe('GET');
  });
});
