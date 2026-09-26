import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { SportsService } from './sports.service';

const api = `${environment.apiUrl}/sports`;

describe('SportsService', () => {
  let service: SportsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(SportsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('lists sports, optionally including inactive ones', () => {
    service.getSports().subscribe();
    expect(httpMock.expectOne(`${api}?includeInactive=false`).request.method).toBe('GET');

    service.getSports(true).subscribe();
    httpMock.expectOne(`${api}?includeInactive=true`);
  });

  it('creates, renames and toggles a sport', () => {
    service.createSport({ name: 'Hockey' }).subscribe();
    const create = httpMock.expectOne(api);
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual({ name: 'Hockey' });

    service.updateSport('s1', { name: 'Hockey sobre césped' }).subscribe();
    expect(httpMock.expectOne(`${api}/s1`).request.method).toBe('PUT');

    service.setSportActive('s1', false).subscribe();
    expect(httpMock.expectOne(`${api}/s1/deactivate`).request.method).toBe('POST');

    service.setSportActive('s1', true).subscribe();
    httpMock.expectOne(`${api}/s1/activate`);
  });

  it('manages categories', () => {
    const request = { name: 'Mini', gender: 'Mixed' as const, minAge: 5, maxAge: 10 };

    service.addCategory('s1', request).subscribe();
    const add = httpMock.expectOne(`${api}/s1/categories`);
    expect(add.request.method).toBe('POST');
    expect(add.request.body).toEqual(request);

    service.updateCategory('s1', 'c1', request).subscribe();
    expect(httpMock.expectOne(`${api}/s1/categories/c1`).request.method).toBe('PUT');

    service.setCategoryActive('s1', 'c1', false).subscribe();
    httpMock.expectOne(`${api}/s1/categories/c1/deactivate`);
  });

  it('manages fees', () => {
    service.getFees('s1').subscribe();
    expect(httpMock.expectOne(`${api}/s1/fees`).request.method).toBe('GET');

    service.addFee('s1', { amount: 15000, validFrom: '2026-10-01' }).subscribe();
    const add = httpMock.expectOne((r) => r.method === 'POST' && r.url === `${api}/s1/fees`);
    expect(add.request.body).toEqual({ amount: 15000, validFrom: '2026-10-01' });

    service.removeFee('s1', 'f1').subscribe();
    expect(httpMock.expectOne(`${api}/s1/fees/f1`).request.method).toBe('DELETE');
  });
});
