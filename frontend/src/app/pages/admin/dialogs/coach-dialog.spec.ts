import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { Category } from '../../../types/sport.type';
import { startOfToday, toIsoDate } from '../../../utils/dates';
import { CoachDialog, CoachDialogData } from './coach-dialog';

const categories: Category[] = [
  { id: 'c1', name: 'Sub 14', gender: 'Female', minAge: 13, maxAge: 14, isActive: true },
  { id: 'c2', name: 'Sub 14', gender: 'Male', minAge: 13, maxAge: 14, isActive: true },
];

const assignment = { id: 'a1' };

describe('CoachDialog', () => {
  let fixture: ComponentFixture<CoachDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(data: Partial<CoachDialogData> = {}) {
    save = vi.fn().mockReturnValue(of(assignment));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [CoachDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { categories, save, ...data } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(CoachDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const type = async (input: HTMLInputElement, value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const email = () => el.querySelector<HTMLInputElement>('input[type=email]')!;
  const choose = async (select: number, label: string) => {
    el.querySelectorAll<HTMLElement>('mat-select .mat-mdc-select-trigger')[select].click();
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

  it('assigns a head coach from today to the chosen category', async () => {
    await render();
    await type(email(), 'profe@parquesur.test');
    await choose(0, 'Sub 14 · Masculina');

    await submit();

    expect(save).toHaveBeenCalledWith({
      email: 'profe@parquesur.test',
      categoryId: 'c2',
      role: 'HeadCoach',
      from: toIsoDate(startOfToday()),
    });
    expect(close).toHaveBeenCalledWith(assignment);
  });

  it('starts with the given category and lets choose the role and the date', async () => {
    await render({ categoryId: 'c1' });
    await type(email(), 'ayudante@parquesur.test');
    await choose(1, 'Ayudante');
    await type(
      el.querySelector<HTMLInputElement>('input[placeholder="dd/mm/aaaa"]')!,
      '01/03/2027',
    );

    await submit();

    expect(save).toHaveBeenCalledWith({
      email: 'ayudante@parquesur.test',
      categoryId: 'c1',
      role: 'Assistant',
      from: '2027-03-01',
    });
  });

  it('requires a valid email and the category', async () => {
    await render();

    await submit();
    expect(el.textContent).toContain('Introduce el email');
    expect(el.textContent).toContain('Elige la categoría');

    await type(email(), 'profe');
    expect(el.textContent).toContain('Introduce un email válido');
    expect(save).not.toHaveBeenCalled();
  });

  it('shows the API error and stays open', async () => {
    await render({
      categoryId: 'c1',
      save: vi.fn().mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 400,
              error: { status: 400, code: 'CoachNotActiveMember' },
            }),
        ),
      ),
    });
    await type(email(), 'profe@parquesur.test');

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain('no es socia activa del club');
  });
});
