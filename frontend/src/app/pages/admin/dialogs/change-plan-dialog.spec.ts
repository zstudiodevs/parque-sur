import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { testMembership } from '../../../components/membership/membership.testing';
import { MembershipsService } from '../../../services/memberships.service';
import { PlansService } from '../../../services/plans.service';
import { Plan } from '../../../types/membership.type';
import { ChangePlanDialog } from './change-plan-dialog';

const plan = (id: string, name: string, overrides: Partial<Plan> = {}): Plan => ({
  id,
  name,
  kind: 'Individual',
  description: null,
  isPublic: true,
  isBonified: false,
  isActive: true,
  currentFee: { id: `f-${id}`, amount: 20000, validFrom: '2026-01-01' },
  ...overrides,
});

const plans = [
  plan('ind', 'Individual'),
  plan('sec', 'Secretaría', {
    isPublic: false,
    isBonified: true,
    currentFee: { id: 'f-sec', amount: 30000, validFrom: '2026-01-01' },
  }),
  plan('staff', 'Personal', { isPublic: false, currentFee: null }),
  plan('old', 'Viejo', { isActive: false }),
];

// La afiliación de prueba está en el plan "Individual" (id `ind`)
const membership = testMembership();

describe('ChangePlanDialog', () => {
  let fixture: ComponentFixture<ChangePlanDialog>;
  let el: HTMLElement;
  let changePlan: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    changePlan = vi.fn().mockReturnValue(of({ ...membership, monthlyTotal: 0 }));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [ChangePlanDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { membership } },
        { provide: MatDialogRef, useValue: { close } },
        { provide: MembershipsService, useValue: { changePlan } },
        { provide: PlansService, useValue: { getPlans: () => of(plans) } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(ChangePlanDialog);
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

  it('offers the other active plans, marking the bonified ones', async () => {
    const labels = (await options()).map((o) => o.textContent?.replace(/\s+/g, ' ').trim());

    expect(labels).toEqual([
      'Secretaría · Individual · $ 30.000 (bonificado)',
      'Personal · Individual (solo personal)',
    ]);
    expect(el.textContent).toContain('El actual es Individual');
    expect(el.textContent).toContain('anúlalas y vuelve a generarlas');
  });

  it('requires choosing a plan', async () => {
    await submit();

    expect(changePlan).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Elige un plan');
  });

  it('changes the plan and closes with the updated membership', async () => {
    (await options())[0].click();
    await fixture.whenStable();

    await submit();

    expect(changePlan).toHaveBeenCalledWith('ms1', 'sec');
    expect(close).toHaveBeenCalledWith(expect.objectContaining({ monthlyTotal: 0 }));
  });

  it('shows the API error and stays open', async () => {
    changePlan.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { status: 400, code: 'IndividualPlanMemberLimit' },
          }),
      ),
    );
    (await options())[1].click();
    await fixture.whenStable();

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'Un plan individual solo admite al titular.',
    );
  });
});
