import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { PlansService } from '../../../services/plans.service';
import { Plan } from '../../../types/membership.type';
import { NewMembershipDialog } from './new-membership-dialog';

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
  plan('staff', 'Personal bonificado', { isPublic: false, currentFee: null }),
  plan('old', 'Viejo', { isActive: false }),
];

describe('NewMembershipDialog', () => {
  let fixture: ComponentFixture<NewMembershipDialog>;
  let el: HTMLElement;
  let create: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    create = vi.fn().mockReturnValue(of({ id: 'ms1' }));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [NewMembershipDialog],
      providers: [
        { provide: MatDialogRef, useValue: { close } },
        { provide: MembershipsService, useValue: { create } },
        { provide: PlansService, useValue: { getPlans: () => of(plans) } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(NewMembershipDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  const typeEmail = async (value: string) => {
    const input = el.querySelector('input')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const options = async () => {
    el.querySelector<HTMLElement>('mat-select .mat-mdc-select-trigger')!.click();
    await fixture.whenStable();
    return [...document.querySelectorAll<HTMLElement>('mat-option')];
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('offers the active plans, marking the ones only for the staff', async () => {
    const labels = (await options()).map((o) => o.textContent?.replace(/\s+/g, ' ').trim());

    expect(labels).toEqual([
      'Individual · $ 20.000',
      'Personal bonificado · Individual (solo personal)',
    ]);
  });

  it('creates the membership for the email and plan', async () => {
    await typeEmail('socio@parquesur.test');
    (await options())[1].click();
    await fixture.whenStable();

    await submit();

    expect(create).toHaveBeenCalledWith('socio@parquesur.test', 'staff');
    expect(close).toHaveBeenCalledWith({ id: 'ms1' });
  });

  it('requires the email and the plan', async () => {
    await submit();

    expect(create).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Introduce el email');
    expect(el.textContent).toContain('Elige un plan');
  });

  it('shows the API error and stays open', async () => {
    create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({ status: 409, error: { status: 409, code: 'UserAlreadyMember' } }),
      ),
    );
    await typeEmail('socio@parquesur.test');
    (await options())[0].click();
    await fixture.whenStable();

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'Esa persona ya forma parte de una afiliación.',
    );
  });
});
