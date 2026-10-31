import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { PlansService } from '../../../services/plans.service';
import { Plan } from '../../../types/membership.type';
import { PlanDialog, PlanDialogData } from './plan-dialog';

const plan: Plan = {
  id: 'p1',
  name: 'Grupo familiar',
  kind: 'Family',
  description: 'Titular y familia',
  isPublic: true,
  isActive: true,
  currentFee: null,
};

describe('PlanDialog', () => {
  let fixture: ComponentFixture<PlanDialog>;
  let el: HTMLElement;
  let service: { createPlan: ReturnType<typeof vi.fn>; updatePlan: ReturnType<typeof vi.fn> };
  let close: ReturnType<typeof vi.fn>;

  async function render(data: PlanDialogData = {}) {
    service = {
      createPlan: vi.fn().mockReturnValue(of(plan)),
      updatePlan: vi.fn().mockReturnValue(of(plan)),
    };
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [PlanDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: { close } },
        { provide: PlansService, useValue: service },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(PlanDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const type = async (selector: string, value: string) => {
    const field = el.querySelector<HTMLInputElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const selectKind = async (label: string) => {
    el.querySelector<HTMLElement>('mat-select .mat-mdc-select-trigger')!.click();
    await fixture.whenStable();
    [...document.querySelectorAll<HTMLElement>('mat-option')]
      .find((o) => o.textContent?.trim() === label)!
      .click();
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('creates a public plan with the chosen kind', async () => {
    await render();
    expect(el.textContent).toContain('Nuevo plan');
    await type('input', ' Grupo familiar ');
    await selectKind('Grupo familiar');

    await submit();

    expect(service.createPlan).toHaveBeenCalledWith({
      name: 'Grupo familiar',
      description: null,
      isPublic: true,
      kind: 'Family',
    });
    expect(close).toHaveBeenCalledWith(plan);
  });

  it('requires the name and the kind', async () => {
    await render();

    await submit();

    expect(service.createPlan).not.toHaveBeenCalled();
    expect(el.textContent).toContain('Introduce un nombre');
    expect(el.textContent).toContain('Elige el tipo');
  });

  it('edits a plan without letting change its kind', async () => {
    await render({ plan });
    expect(el.textContent).toContain('Editar plan');
    expect(el.querySelector('mat-select')).toBeNull();
    expect(el.querySelector('input')!.value).toBe('Grupo familiar');

    await type('textarea', '   ');
    el.querySelector<HTMLButtonElement>('mat-slide-toggle button')!.click();
    await submit();

    expect(service.updatePlan).toHaveBeenCalledWith('p1', {
      name: 'Grupo familiar',
      description: null,
      isPublic: false,
    });
  });

  it('shows the API error and stays open', async () => {
    await render({ plan });
    service.updatePlan.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { status: 409, code: 'PlanNameAlreadyExists' },
          }),
      ),
    );

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'Ya existe un plan con ese nombre.',
    );
  });
});
