import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { BillingService } from './billing.service';

const api = `${environment.apiUrl}/billing`;

describe('BillingService', () => {
  let service: BillingService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(BillingService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('reads my account, an account and the stats', () => {
    service.getMine().subscribe();
    httpMock.expectOne(`${api}/me`);

    service.getAccount('m1').subscribe();
    httpMock.expectOne(`${api}/memberships/m1`);

    service.getStats().subscribe();
    httpMock.expectOne(`${api}/stats`);
  });

  it('registers and voids payments', () => {
    const request = { amount: 15000, method: 'Cash' as const, paidOn: '2026-09-20', note: null };

    service.registerPayment('m1', request).subscribe();
    const register = httpMock.expectOne(`${api}/memberships/m1/payments`);
    expect(register.request.method).toBe('POST');
    expect(register.request.body).toEqual(request);

    service.voidPayment('p1', 'Rechazada').subscribe();
    expect(httpMock.expectOne(`${api}/payments/p1/void`).request.body).toEqual({
      reason: 'Rechazada',
    });
  });

  it('creates and voids charges', () => {
    service.createCharge('m1', '2026-08').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/m1/charges`).request.body).toEqual({
      month: '2026-08',
    });

    service.voidCharge('c1', 'Error').subscribe();
    expect(httpMock.expectOne(`${api}/charges/c1/void`).request.body).toEqual({ reason: 'Error' });
  });

  it('searches debtors with the filters', () => {
    service.searchDebtors().subscribe();
    httpMock.expectOne(`${api}/debtors?page=1&pageSize=20&minOverdue=1`);

    service.exportDebtors({ search: 'pérez', minOverdue: 2 }).subscribe();
    const exported = httpMock.expectOne(
      (r) =>
        r.url === `${api}/debtors/export` &&
        r.params.keys().join() === 'minOverdue,search' &&
        r.params.get('minOverdue') === '2' &&
        r.params.get('search') === 'pérez',
    );
    expect(exported.request.responseType).toBe('blob');
    exported.flush(new Blob(['x']));

    service.searchDebtors({ search: 'pérez', minOverdue: 2, page: 3, pageSize: 10 }).subscribe();
    httpMock.expectOne(
      (req) =>
        req.url === `${api}/debtors` &&
        req.params.get('search') === 'pérez' &&
        req.params.get('minOverdue') === '2' &&
        req.params.get('page') === '3' &&
        req.params.get('pageSize') === '10',
    );
  });
});
