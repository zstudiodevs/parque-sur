import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { SportsService } from '../../../services/sports.service';
import { EnrollmentsList } from './enrollments-list';

describe('EnrollmentsList', () => {
  let search: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    search = vi.fn().mockReturnValue(of({ items: [], total: 0, page: 1, pageSize: 20 }));
    await TestBed.configureTestingModule({
      imports: [EnrollmentsList],
      providers: [
        provideRouter([]),
        { provide: EnrollmentsService, useValue: { search } },
        { provide: SportsService, useValue: { getSports: vi.fn().mockReturnValue(of([])) } },
      ],
    }).compileComponents();
  });

  it('starts on the pending view of every sport by default', async () => {
    const fixture = TestBed.createComponent(EnrollmentsList);
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Pending', sportId: null }),
    );
  });

  it('applies the filters from the query params', async () => {
    const fixture = TestBed.createComponent(EnrollmentsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('status', 'Active');
    fixture.componentRef.setInput('sportId', 's1');
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Active', sportId: 's1' }),
    );
  });
});
