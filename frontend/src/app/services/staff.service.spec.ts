import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { StaffService } from './staff.service';

const api = `${environment.apiUrl}/staff`;

describe('StaffService', () => {
  let service: StaffService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(StaffService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('gets the staff', () => {
    service.getStaff().subscribe();
    expect(httpMock.expectOne(api).request.method).toBe('GET');
  });

  it('assigns and removes a role', () => {
    const request = { email: 'sofia@parquesur.test', role: 'Secretary' as const };
    service.assign(request).subscribe();
    const assign = httpMock.expectOne(api);
    expect(assign.request.method).toBe('POST');
    expect(assign.request.body).toEqual(request);

    service.remove('u1', 'Secretary').subscribe();
    expect(httpMock.expectOne(`${api}/u1/roles/Secretary`).request.method).toBe('DELETE');
  });
});
