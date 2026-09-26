import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environment/environment';
import { AuthStore } from '../stores/auth.store';
import { UpdateProfileRequest, User } from '../types/user.type';
import { UsersService } from './users.service';

const request: UpdateProfileRequest = {
  firstName: 'Ana',
  lastName: 'García',
  address: 'Calle 123',
  city: 'La Plata',
  birthDate: '1990-05-01',
  gender: 'Female',
  phoneNumber: '+5492211234567',
};

describe('UsersService', () => {
  let service: UsersService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(UsersService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('updates the profile and stores the returned user', () => {
    service.updateProfile(request).subscribe();
    const req = httpMock.expectOne(`${environment.apiUrl}/users/me`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(request);

    const user: User = { id: 'u1', email: 'ana@parquesur.test', ...request };
    req.flush(user);
    expect(TestBed.inject(AuthStore).user()).toEqual(user);
  });
});
