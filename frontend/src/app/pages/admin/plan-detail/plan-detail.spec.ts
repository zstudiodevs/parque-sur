import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { PlansService } from '../../../services/plans.service';
import { Fee } from '../../../types/fee.type';
import { Plan } from '../../../types/membership.type';
import { FeeDialogData } from '../dialogs/fee-dialog';
import { PlanDetail } from './plan-detail';

const plan = (overrides: Partial<Plan> = {}): Plan => ({
  id: 'p1',
  name: 'Grupo familiar',
  kind: 'Family',
  description: 'Titular y familia',
  isPublic: true,
  isBonified: false,
  isActive: true,
  currentFee: { id: 'f1', amount: 35000, validFrom: '2026-01-01' },
  ...overrides,
});

const fees: Fee[] = [
  { id: 'f2', amount: 40000, validFrom: '2099-01-01' },
  { id: 'f1', amount: 35000, validFrom: '2026-01-01' },
];

describe('PlanDetail', () => {
  let fixture: ComponentFixture<PlanDetail>;
  let el: HTMLElement;
  let service: {
    getPlan: ReturnType<typeof vi.fn>;
    getFees: ReturnType<typeof vi.fn>;
    setPlanActive: ReturnType<typeof vi.fn>;
    addFee: ReturnType<typeof vi.fn>;
    removeFee: ReturnType<typeof vi.fn>;
  };
  let dialog: { open: ReturnType<typeof vi.fn> };
  let snackBar: { open: ReturnType<typeof vi.fn> };

  /** Cada diálogo que se abra se cierra con el valor siguiente. */
  const dialogsReturn = (...results: unknown[]) => {
    for (const result of results) {
      dialog.open.mockReturnValueOnce({ afterClosed: () => of(result) });
    }
  };
  const button = (label: string) =>
    [...el.querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes(label),
    )!;

  async function render(current = plan()) {
    service = {
      getPlan: vi.fn().mockReturnValue(of(current)),
      getFees: vi.fn().mockReturnValue(of(fees)),
      setPlanActive: vi.fn(),
      addFee: vi.fn(),
      removeFee: vi.fn().mockReturnValue(of(undefined)),
    };
    dialog = { open: vi.fn() };
    snackBar = { open: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [PlanDetail],
      providers: [
        provideRouter([]),
        { provide: PlansService, useValue: service },
        { provide: MatDialog, useValue: dialog },
        { provide: MatSnackBar, useValue: snackBar },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(PlanDetail);
    fixture.componentRef.setInput('id', 'p1');
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  it('shows the plan with its kind, description and fees', async () => {
    await render();

    expect(service.getPlan).toHaveBeenCalledWith('p1');
    expect(service.getFees).toHaveBeenCalledWith('p1');
    expect(el.querySelector('h1')?.textContent).toBe('Grupo familiar');
    expect(el.querySelector('.title')?.textContent).toContain('Grupo familiar');
    expect(el.textContent).toContain('Titular y familia');
    expect(el.querySelectorAll('.fee-list li')).toHaveLength(2);
  });

  it('marks a plan only for the staff', async () => {
    await render(plan({ isPublic: false }));

    expect(el.querySelector('.title')?.textContent).toContain('Solo personal');
  });

  it('shows the edited plan', async () => {
    await render();
    dialogsReturn(plan({ name: 'Familia' }));

    button('Editar').click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1]).toEqual({ data: { plan: plan() } });
    expect(el.querySelector('h1')?.textContent).toBe('Familia');
  });

  it('asks before deactivating', async () => {
    await render();
    service.setPlanActive.mockReturnValue(of(plan({ isActive: false })));
    dialogsReturn(true);

    button('Desactivar').click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1].data.confirmLabel).toBe('Desactivar');
    expect(service.setPlanActive).toHaveBeenCalledWith('p1', false);
    expect(snackBar.open).toHaveBeenCalledWith('Plan desactivado', undefined, { duration: 3000 });
    expect(el.querySelector('.title')?.textContent).toContain('Inactivo');
  });

  it('does not deactivate if the confirmation is cancelled', async () => {
    await render();
    dialogsReturn(false);

    button('Desactivar').click();

    expect(service.setPlanActive).not.toHaveBeenCalled();
  });

  it('activates without asking', async () => {
    await render(plan({ isActive: false }));
    service.setPlanActive.mockReturnValue(of(plan()));

    button('Activar').click();
    await fixture.whenStable();

    expect(dialog.open).not.toHaveBeenCalled();
    expect(service.setPlanActive).toHaveBeenCalledWith('p1', true);
    expect(snackBar.open).toHaveBeenCalledWith('Plan activado', undefined, { duration: 3000 });
  });

  it('adds a fee after the latest one and reloads', async () => {
    await render();
    dialogsReturn({ id: 'f3', amount: 45000, validFrom: '2099-06-01' });

    button('Nueva cuota').click();
    await fixture.whenStable();

    const data = dialog.open.mock.calls[0][1].data as FeeDialogData;
    expect(data.latestValidFrom).toBe('2099-01-01');
    data.save({ amount: 45000, validFrom: '2099-06-01' });
    expect(service.addFee).toHaveBeenCalledWith('p1', { amount: 45000, validFrom: '2099-06-01' });
    expect(service.getFees).toHaveBeenCalledTimes(2);
    expect(service.getPlan).toHaveBeenCalledTimes(2);
    expect(snackBar.open).toHaveBeenCalledWith('Cuota creada', undefined, { duration: 3000 });
  });

  it('removes a scheduled fee after confirming', async () => {
    await render();
    dialogsReturn(true);

    el.querySelector<HTMLButtonElement>('[aria-label="Quitar monto programado"]')!.click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1].data.message.replace(/\s/g, ' ')).toContain('$ 40.000');
    expect(service.removeFee).toHaveBeenCalledWith('p1', 'f2');
    expect(snackBar.open).toHaveBeenCalledWith('Cuota quitada', undefined, { duration: 3000 });
  });

  it('shows action errors', async () => {
    await render(plan({ isActive: false }));
    service.setPlanActive.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 404, error: { status: 404 } })),
    );

    button('Activar').click();

    expect(snackBar.open).toHaveBeenCalledWith(expect.any(String), 'Cerrar', { duration: 6000 });
  });

  it('shows when the plan does not exist', async () => {
    service = undefined!;
    await TestBed.configureTestingModule({
      imports: [PlanDetail],
      providers: [
        provideRouter([]),
        {
          provide: PlansService,
          useValue: {
            getPlan: () => throwError(() => new HttpErrorResponse({ status: 404 })),
            getFees: () => of([]),
          },
        },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(PlanDetail);
    fixture.componentRef.setInput('id', 'nope');
    el = fixture.nativeElement;
    await fixture.whenStable();

    expect(el.querySelector('[role=alert]')).not.toBeNull();
    expect(el.querySelector('a.eyebrow')?.getAttribute('href')).toBe('/admin/plans');
  });
});
