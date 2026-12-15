import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { MembershipsService } from './memberships.service';
import { PlansService } from './plans.service';

const api = environment.apiUrl;

describe('MembershipsService', () => {
  let service: MembershipsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(MembershipsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('manages the own membership under /me', () => {
    service.getMine().subscribe();
    expect(httpMock.expectOne(`${api}/memberships/me`).request.method).toBe('GET');

    service.requestMembership('p1').subscribe();
    const request = httpMock.expectOne(
      (r) => r.method === 'POST' && r.url === `${api}/memberships/me`,
    );
    expect(request.request.body).toEqual({ planId: 'p1' });

    service.withdrawMine().subscribe();
    httpMock.expectOne(`${api}/memberships/me/withdraw`);

    service.addMyMemberWithAccount('ana@example.com').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/me/members/account`).request.body).toEqual({
      email: 'ana@example.com',
    });

    const minor = {
      firstName: 'Sol',
      lastName: 'Pérez',
      birthDate: '2018-01-01',
      gender: 'Female' as const,
    };
    service.addMyMinor(minor).subscribe();
    expect(httpMock.expectOne(`${api}/memberships/me/members/minor`).request.body).toEqual(minor);

    service.removeMyMember('m1').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/me/members/m1`).request.method).toBe('DELETE');
  });

  it('gets the club stats', () => {
    service.getStats().subscribe();
    expect(httpMock.expectOne(`${api}/memberships/stats`).request.method).toBe('GET');

    service.getAlerts().subscribe();
    expect(httpMock.expectOne(`${api}/memberships/stats/alerts`).request.method).toBe('GET');

    service.getComposition().subscribe();
    expect(httpMock.expectOne(`${api}/memberships/stats/composition`).request.method).toBe('GET');

    service.getTrends().subscribe();
    expect(httpMock.expectOne(`${api}/memberships/stats/trends?months=6`).request.method).toBe(
      'GET',
    );

    service.getRevenue().subscribe();
    expect(httpMock.expectOne(`${api}/memberships/stats/revenue`).request.method).toBe('GET');
  });

  it('searches with only the filters that are set', () => {
    service.search().subscribe();
    httpMock.expectOne(`${api}/memberships?page=1&pageSize=20`);

    service.search({ status: 'Active', pendingMembers: true }).subscribe();
    httpMock.expectOne(`${api}/memberships?page=1&pageSize=20&status=Active&pendingMembers=true`);

    service.search({ status: 'Pending', search: ' ana ', page: 2, pageSize: 10 }).subscribe();
    httpMock.expectOne(`${api}/memberships?page=2&pageSize=10&status=Pending&search=ana`);

    service.search({ gender: 'Female', planId: 'p1' }).subscribe();
    httpMock.expectOne(`${api}/memberships?page=1&pageSize=20&gender=Female&planId=p1`);

    service.export({ status: 'Active', gender: 'Male', planId: 'p1', page: 3 }).subscribe();
    const exported = httpMock.expectOne(
      `${api}/memberships/export?status=Active&gender=Male&planId=p1`,
    );
    expect(exported.request.responseType).toBe('blob');
  });

  it('reviews memberships and members', () => {
    service.approve('ms1').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/ms1/approve`).request.body).toEqual({
      planId: null,
    });

    service.approve('ms1', 'p2').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/ms1/approve`).request.body).toEqual({
      planId: 'p2',
    });

    service.changePlan('ms1', 'p3').subscribe();
    const changePlan = httpMock.expectOne(`${api}/memberships/ms1/plan`);
    expect([changePlan.request.method, changePlan.request.body]).toEqual(['PUT', { planId: 'p3' }]);

    service.reject('ms1', 'Falta documentación').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/ms1/reject`).request.body).toEqual({
      reason: 'Falta documentación',
    });

    service.create('ana@example.com', 'p1').subscribe();
    expect(
      httpMock.expectOne((r) => r.method === 'POST' && r.url === `${api}/memberships`).request.body,
    ).toEqual({
      email: 'ana@example.com',
      planId: 'p1',
    });

    service.approveMember('ms1', 'm1').subscribe();
    httpMock.expectOne(`${api}/memberships/ms1/members/m1/approve`);

    service.removeMember('ms1', 'm1').subscribe();
    expect(httpMock.expectOne(`${api}/memberships/ms1/members/m1`).request.method).toBe('DELETE');
  });
});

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

  it('lists public plans or, for admins, all of them', () => {
    service.getPlans().subscribe();
    httpMock.expectOne(`${api}/plans?includeAll=false`);

    service.getPlans(true).subscribe();
    httpMock.expectOne(`${api}/plans?includeAll=true`);
  });

  it('manages plans and their fees', () => {
    service
      .createPlan({
        name: 'Individual',
        kind: 'Individual',
        description: null,
        isPublic: true,
        isBonified: false,
      })
      .subscribe();
    expect(httpMock.expectOne(`${api}/plans`).request.method).toBe('POST');

    service.setPlanActive('p1', false).subscribe();
    httpMock.expectOne(`${api}/plans/p1/deactivate`);

    service.addFee('p1', { amount: 20000, validFrom: '2026-10-01' }).subscribe();
    expect(
      httpMock.expectOne((r) => r.method === 'POST' && r.url === `${api}/plans/p1/fees`).request
        .body,
    ).toEqual({
      amount: 20000,
      validFrom: '2026-10-01',
    });

    service.removeFee('p1', 'f1').subscribe();
    expect(httpMock.expectOne(`${api}/plans/p1/fees/f1`).request.method).toBe('DELETE');
  });
});
