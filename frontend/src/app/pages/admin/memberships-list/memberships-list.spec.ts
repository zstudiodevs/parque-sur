import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { By } from '@angular/platform-browser';
import { ExportButton } from '../../../components/export-button/export-button';
import { of } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { PlansService } from '../../../services/plans.service';
import { Plan } from '../../../types/membership.type';
import { MembershipsList } from './memberships-list';

/** La descarga que el botón "Exportar a Excel" haría con los filtros actuales. */
function exportDownload(fixture: { debugElement: import('@angular/core').DebugElement }) {
  const button = fixture.debugElement.query(By.directive(ExportButton));
  return (button.componentInstance as ExportButton).download()();
}

const PLAN_ID = '0193a3b4-1c2d-7e8f-9a0b-1c2d3e4f5a6b';

const plan = (overrides: Partial<Plan>): Plan =>
  ({
    id: PLAN_ID,
    name: 'Grupo familiar',
    kind: 'Family',
    description: null,
    isPublic: true,
    isBonified: false,
    isActive: true,
    currentFee: null,
    ...overrides,
  }) as Plan;

describe('MembershipsList', () => {
  let search: ReturnType<typeof vi.fn>;
  let getPlans: ReturnType<typeof vi.fn>;
  let exportFn: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    search = vi.fn().mockReturnValue(of({ items: [], total: 0, page: 1, pageSize: 20 }));
    exportFn = vi.fn().mockReturnValue(of(new Blob()));
    getPlans = vi
      .fn()
      .mockReturnValue(
        of([plan({}), plan({ id: 'plan-viejo', name: 'Socio vitalicio', isActive: false })]),
      );
    await TestBed.configureTestingModule({
      imports: [MembershipsList],
      providers: [
        provideRouter([]),
        { provide: MembershipsService, useValue: { search, export: exportFn } },
        { provide: PlansService, useValue: { getPlans } },
      ],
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

  it('applies the gender and plan filters from the query params', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('gender', 'Female');
    fixture.componentRef.setInput('planId', PLAN_ID);
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ gender: 'Female', planId: PLAN_ID, page: 1 }),
    );
    expect(getPlans).toHaveBeenCalledWith(true);
  });

  it('ignores an unknown gender and a plan id that is not a guid', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('gender', 'Otro');
    fixture.componentRef.setInput('planId', 'no-es-un-id');
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ gender: null, planId: null, page: 1 }),
    );
  });

  it('does not apply the gender and plan filters on the pending view', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('gender', 'Male');
    fixture.componentRef.setInput('planId', PLAN_ID);
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(expect.objectContaining({ status: 'Pending', page: 1 }));
    expect(search.mock.calls.every(([criteria]) => !criteria.gender && !criteria.planId)).toBe(
      true,
    );
  });

  it('offers every plan, marking the inactive ones', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('view', 'all');
    await fixture.whenStable();

    const component = fixture.componentInstance as unknown as {
      planOptions: () => { id: string; label: string }[];
    };
    expect(component.planOptions().map((option) => option.label)).toEqual([
      'Grupo familiar',
      'Socio vitalicio (inactivo)',
    ]);
  });

  it('explains that nothing matches the filters', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('gender', 'Male');
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'No hay afiliaciones que coincidan con los filtros.',
    );
  });

  it('exports with the filters applied, without the page', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('gender', 'Male');
    fixture.componentRef.setInput('planId', PLAN_ID);
    await fixture.whenStable();

    exportDownload(fixture).subscribe();

    expect(exportFn).toHaveBeenCalledWith({
      status: null,
      pendingMembers: false,
      search: '',
      gender: 'Male',
      planId: PLAN_ID,
    });
  });

  it('exports the pending requests from the pending view', async () => {
    const fixture = TestBed.createComponent(MembershipsList);
    await fixture.whenStable();

    exportDownload(fixture).subscribe();

    expect(exportFn).toHaveBeenCalledWith({ status: 'Pending', pendingMembers: false, search: '' });
  });
});
