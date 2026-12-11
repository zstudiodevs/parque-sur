import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { PlansService } from './plans.service';

const api = `${environment.apiUrl}/plans`;

describe('PlansService', () => {
  let service: PlansService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(PlansService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('lists the public plans or, for an Admin, all of them', () => {
    service.getPlans().subscribe();
    expect(httpMock.expectOne(`${api}?includeAll=false`).request.method).toBe('GET');

    service.getPlans(true).subscribe();
    httpMock.expectOne(`${api}?includeAll=true`);
  });

  it('gets, creates and updates a plan', () => {
    service.getPlan('p1').subscribe();
    expect(httpMock.expectOne(`${api}/p1`).request.method).toBe('GET');

    const request = {
      name: 'Grupo familiar',
      kind: 'Family' as const,
      description: null,
      isPublic: true,
      isBonified: false,
    };
    service.createPlan(request).subscribe();
    const create = httpMock.expectOne(api);
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(request);

    service
      .updatePlan('p1', {
        name: 'Familia',
        description: 'Hasta 6',
        isPublic: false,
        isBonified: true,
      })
      .subscribe();
    const update = httpMock.expectOne(`${api}/p1`);
    expect(update.request.method).toBe('PUT');
    expect(update.request.body).toEqual({
      name: 'Familia',
      description: 'Hasta 6',
      isPublic: false,
      isBonified: true,
    });
  });

  it('activates and deactivates a plan', () => {
    service.setPlanActive('p1', false).subscribe();
    expect(httpMock.expectOne(`${api}/p1/deactivate`).request.method).toBe('POST');

    service.setPlanActive('p1', true).subscribe();
    expect(httpMock.expectOne(`${api}/p1/activate`).request.method).toBe('POST');
  });

  it('manages the fee history', () => {
    service.getFees('p1').subscribe();
    expect(httpMock.expectOne(`${api}/p1/fees`).request.method).toBe('GET');

    service.addFee('p1', { amount: 15000, validFrom: '2026-11-01' }).subscribe();
    const add = httpMock.expectOne(`${api}/p1/fees`);
    expect(add.request.method).toBe('POST');
    expect(add.request.body).toEqual({ amount: 15000, validFrom: '2026-11-01' });

    service.removeFee('p1', 'f1').subscribe();
    expect(httpMock.expectOne(`${api}/p1/fees/f1`).request.method).toBe('DELETE');
  });
});
