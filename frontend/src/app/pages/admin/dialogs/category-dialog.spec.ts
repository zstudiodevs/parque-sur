import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { SportsService } from '../../../services/sports.service';
import { CategoryDialog, CategoryDialogData } from './category-dialog';

describe('CategoryDialog', () => {
  let fixture: ComponentFixture<CategoryDialog>;
  let el: HTMLElement;
  let sportsService: {
    addCategory: ReturnType<typeof vi.fn>;
    updateCategory: ReturnType<typeof vi.fn>;
  };
  let dialogRef: { close: ReturnType<typeof vi.fn> };

  const setInput = (index: number, value: string) => {
    const input = el.querySelectorAll<HTMLInputElement>('input')[index];
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };
  const selectGender = (label: string) => {
    el.querySelector<HTMLElement>('mat-select .mat-mdc-select-trigger')!.click();
    fixture.detectChanges();
    [...document.querySelectorAll<HTMLElement>('mat-option')]
      .find((o) => o.textContent?.trim() === label)!
      .click();
    fixture.detectChanges();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const create = async (data: CategoryDialogData) => {
    await TestBed.configureTestingModule({
      imports: [CategoryDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: SportsService, useValue: sportsService },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(CategoryDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  };

  beforeEach(() => {
    sportsService = { addCategory: vi.fn(), updateCategory: vi.fn() };
    dialogRef = { close: vi.fn() };
  });

  it('only allows mixed categories up to 10 years old', async () => {
    await create({ sportId: 's1' });
    setInput(0, 'Sub-12');
    selectGender('Mixta');
    setInput(2, '12');
    await submit();

    expect(el.textContent).toContain('Máximo 10 en mixtas');
    expect(sportsService.addCategory).not.toHaveBeenCalled();
  });

  it('creates the category and closes with it', async () => {
    const saved = {
      id: 'c1',
      name: 'Mini',
      gender: 'Mixed',
      minAge: 5,
      maxAge: 10,
      isActive: true,
    };
    sportsService.addCategory.mockReturnValue(of(saved));
    await create({ sportId: 's1' });

    setInput(0, ' Mini ');
    selectGender('Mixta');
    setInput(1, '5');
    setInput(2, '10');
    await submit();

    expect(sportsService.addCategory).toHaveBeenCalledWith('s1', {
      name: 'Mini',
      gender: 'Mixed',
      minAge: 5,
      maxAge: 10,
    });
    expect(dialogRef.close).toHaveBeenCalledWith(saved);
  });

  it('validates the age range', async () => {
    await create({ sportId: 's1' });
    setInput(0, 'Juveniles');
    selectGender('Femenina');
    setInput(1, '18');
    setInput(2, '15');
    await submit();

    expect(el.textContent).toContain('No puede ser menor que la mínima');
    expect(sportsService.addCategory).not.toHaveBeenCalled();
  });

  it('edits an existing category and shows API errors translated', async () => {
    sportsService.updateCategory.mockReturnValue(
      throwError(
        () => new HttpErrorResponse({ status: 400, error: { code: 'CategoryDuplicate' } }),
      ),
    );
    await create({
      sportId: 's1',
      category: {
        id: 'c1',
        name: '1ra A',
        gender: 'Female',
        minAge: null,
        maxAge: null,
        isActive: true,
      },
    });

    expect(el.querySelector('h2')?.textContent).toContain('Editar categoría');
    setInput(0, '1ra B');
    await submit();

    expect(sportsService.updateCategory).toHaveBeenCalledWith('s1', 'c1', {
      name: '1ra B',
      gender: 'Female',
      minAge: null,
      maxAge: null,
    });
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'ya tiene una categoría con ese nombre',
    );
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
