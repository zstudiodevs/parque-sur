import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter, Router } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { PlansService } from '../../../services/plans.service';
import { Plan } from '../../../types/membership.type';
import { PlansList } from './plans-list';

const plans: Plan[] = [
  {
    id: 'p1',
    name: 'Grupo familiar',
    kind: 'Family',
    description: null,
    isPublic: true,
    isBonified: false,
    isActive: true,
    currentFee: { id: 'f1', amount: 35000, validFrom: '2026-01-01' },
  },
  {
    id: 'p2',
    name: 'Personal bonificado',
    kind: 'Individual',
    description: null,
    isPublic: false,
    isBonified: false,
    isActive: true,
    currentFee: null,
  },
  {
    id: 'p3',
    name: 'Viejo',
    kind: 'Individual',
    description: null,
    isPublic: true,
    isBonified: false,
    isActive: false,
    currentFee: null,
  },
];

describe('PlansList', () => {
  let fixture: ComponentFixture<PlansList>;
  let el: HTMLElement;
  let plansService: { getPlans: ReturnType<typeof vi.fn> };
  let dialog: { open: ReturnType<typeof vi.fn> };

  async function render(response: Observable<Plan[]> = of(plans)) {
    plansService = { getPlans: vi.fn().mockReturnValue(response) };
    dialog = { open: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [PlansList],
      providers: [
        provideRouter([]),
        { provide: PlansService, useValue: plansService },
        { provide: MatDialog, useValue: dialog },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(PlansList);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const cards = () =>
    [...el.querySelectorAll('.card')].map((c) => c.textContent?.replace(/\s+/g, ' '));

  it('lists all the plans with their kind, fee and state', async () => {
    await render();

    expect(plansService.getPlans).toHaveBeenCalledWith(true);
    expect(cards()[0]).toContain('Grupo familiar');
    expect(cards()[0]).toContain('$ 35.000');
    expect(cards()[1]).toContain('Solo personal');
    expect(cards()[1]).toContain('Sin cuota');
    expect(cards()[2]).toContain('Inactivo');
    expect(el.querySelector('.card')?.getAttribute('href')).toBe('/p1');
  });

  it('explains what to do without plans', async () => {
    await render(of([]));

    expect(el.textContent).toContain('Todavía no hay planes.');
  });

  it('shows the error', async () => {
    await render(throwError(() => new HttpErrorResponse({ status: 500 })));

    expect(el.querySelector('[role=alert]')).not.toBeNull();
  });

  it('opens the new plan when it is created', async () => {
    await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    dialog.open.mockReturnValue({ afterClosed: () => of(plans[0]) });

    el.querySelector<HTMLButtonElement>('.header-actions button')!.click();

    expect(dialog.open).toHaveBeenCalledWith(expect.anything(), { data: {} });
    expect(navigate).toHaveBeenCalledWith(['/admin/plans', 'p1']);
  });

  it('stays when the dialog is cancelled', async () => {
    await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate');
    dialog.open.mockReturnValue({ afterClosed: () => of(undefined) });

    el.querySelector<HTMLButtonElement>('.header-actions button')!.click();

    expect(navigate).not.toHaveBeenCalled();
  });
});
