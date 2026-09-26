import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { MembershipsList } from './memberships-list';

describe('MembershipsList', () => {
  let search: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    search = vi.fn().mockReturnValue(of({ items: [], total: 0, page: 1, pageSize: 20 }));
    await TestBed.configureTestingModule({
      imports: [MembershipsList],
      providers: [provideRouter([]), { provide: MembershipsService, useValue: { search } }],
    }).compileComponents();
  });

  it('starts on the pending view', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Pending', pendingMembers: false }),
    );
  });

  it('applies the filters from the query params', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('status', 'Active');
    fixture.componentRef.setInput('pendingMembers', 'true');
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Active', pendingMembers: true }),
    );
    const checkbox = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      '.pending-members input',
    );
    expect(checkbox?.checked).toBe(true);
  });

  it('ignores unknown query param values', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('view', 'nope');
    fixture.componentRef.setInput('status', 'Whatever');
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(expect.objectContaining({ status: 'Pending' }));
  });
});
