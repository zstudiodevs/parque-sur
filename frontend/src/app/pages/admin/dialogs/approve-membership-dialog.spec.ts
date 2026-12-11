import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { PlansService } from '../../../services/plans.service';
import { Member, Membership, Plan } from '../../../types/membership.type';
import { ApproveMembershipDialog } from './approve-membership-dialog';

const plan = (id: string, name: string, overrides: Partial<Plan> = {}): Plan => ({
  id,
  name,
  kind: 'Family',
  description: null,
  isPublic: true,
  isBonified: false,
  isActive: true,
  currentFee: { id: `f-${id}`, amount: 35000, validFrom: '2026-01-01' },
  ...overrides,
});

const plans = [
  plan('fam', 'Grupo familiar'),
  plan('staff', 'Personal bonificado', { kind: 'Individual', isPublic: false, currentFee: null }),
  plan('old', 'Viejo', { isActive: false }),
];

const member = (id: string, status: Member['status']): Member => ({
  id,
  userId: id,
  memberNumber: null,
  status,
  isHolder: id === 'm1',
  firstName: 'Ana',
  lastName: 'Pérez',
  email: null,
  birthDate: '1990-01-01',
  gender: 'Female',
  joinedAt: '2026-09-01T00:00:00Z',
  enrollments: [],
});

const membership: Membership = {
  id: 'ms1',
  status: 'Pending',
  plan: { id: 'fam', name: 'Grupo familiar', kind: 'Family', isBonified: false },
  currentFee: null,
  requestedAt: '2026-09-01T00:00:00Z',
  reviewedAt: null,
  rejectionReason: null,
  members: [member('m1', 'Pending'), member('m2', 'Pending'), member('m3', 'Removed')],
  sportFees: [],
  monthlyTotal: 0,
};

describe('ApproveMembershipDialog', () => {
  let fixture: ComponentFixture<ApproveMembershipDialog>;
  let el: HTMLElement;
  let approve: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    approve = vi.fn().mockReturnValue(of({ ...membership, status: 'Active' }));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [ApproveMembershipDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { membership } },
        { provide: MatDialogRef, useValue: { close } },
        { provide: MembershipsService, useValue: { approve } },
        { provide: PlansService, useValue: { getPlans: () => of(plans) } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(ApproveMembershipDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  const options = async () => {
    el.querySelector<HTMLElement>('mat-select .mat-mdc-select-trigger')!.click();
    await fixture.whenStable();
    return [...document.querySelectorAll<HTMLElement>('mat-option')];
  };

  it('counts the living members and names the requested plan', () => {
    expect(el.textContent).toContain('Se aprobará junto con 2 miembros');
    expect(el.textContent).toContain('El solicitado es Grupo familiar');
  });

  it('offers only the active plans, with their fee', async () => {
    const labels = (await options()).map((o) => o.textContent?.replace(/\s+/g, ' ').trim());

    expect(labels).toEqual([
      'Grupo familiar · $ 35.000',
      'Personal bonificado · Individual (solo personal)',
    ]);
  });

  it('approves with the requested plan without changing it', async () => {
    await submit();

    expect(approve).toHaveBeenCalledWith('ms1', null);
    expect(close).toHaveBeenCalledWith(expect.objectContaining({ status: 'Active' }));
  });

  it('approves with another plan', async () => {
    (await options())[1].click();
    await fixture.whenStable();

    await submit();

    expect(approve).toHaveBeenCalledWith('ms1', 'staff');
  });

  it('shows the API error and stays open', async () => {
    approve.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({ status: 400, error: { status: 400, code: 'PlanNotAvailable' } }),
      ),
    );

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain('Ese plan no está disponible.');
  });
});
