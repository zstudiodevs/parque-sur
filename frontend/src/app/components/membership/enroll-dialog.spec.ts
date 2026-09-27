import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { SportsService } from '../../services/sports.service';
import { Member } from '../../types/membership.type';
import { Sport } from '../../types/sport.type';
import { EnrollDialog, EnrollDialogData } from './enroll-dialog';

const year = new Date().getFullYear();

const sports: Sport[] = [
  {
    id: 'hockey',
    name: 'Hockey',
    isActive: true,
    currentFee: { id: 'f', amount: 15000, validFrom: '2026-01-01' },
    categories: [
      {
        id: 'fem',
        name: '1ra Femenina',
        gender: 'Female',
        minAge: 16,
        maxAge: null,
        isActive: true,
      },
      {
        id: 'masc',
        name: '1ra Masculina',
        gender: 'Male',
        minAge: 16,
        maxAge: null,
        isActive: true,
      },
      { id: 'mini', name: 'Mini', gender: 'Mixed', minAge: 5, maxAge: 10, isActive: true },
    ],
  },
  { id: 'basquet', name: 'Básquet', isActive: true, currentFee: null, categories: [] },
];

/** Mujer de 20 años de edad deportiva este año. */
const member: Member = {
  id: 'm1',
  userId: 'u1',
  memberNumber: 3,
  status: 'Active',
  isHolder: true,
  firstName: 'Ana',
  lastName: 'Pérez',
  email: 'ana@example.com',
  birthDate: `${year - 20}-06-01`,
  gender: 'Female',
  joinedAt: '2026-01-01T00:00:00Z',
  enrollments: [],
};

describe('EnrollDialog', () => {
  let fixture: ComponentFixture<EnrollDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let dialogRef: { close: ReturnType<typeof vi.fn> };

  const create = async (data: Partial<EnrollDialogData> = {}) => {
    save = vi.fn();
    dialogRef = { close: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [EnrollDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { member, save, ...data } },
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: SportsService, useValue: { getSports: () => of(sports) } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(EnrollDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  };
  /** Abre el select y devuelve sus opciones (solo las del último panel abierto). */
  const open = (label: string) => {
    el.querySelector<HTMLElement>(
      `mat-select[aria-label="${label}"] .mat-mdc-select-trigger`,
    )!.click();
    fixture.detectChanges();
    const panel = [...document.querySelectorAll<HTMLElement>('.mat-mdc-select-panel')].at(-1)!;
    return [...panel.querySelectorAll<HTMLElement>('mat-option')];
  };
  const pick = (label: string, option: string) => {
    open(label)
      .find((o) => o.textContent?.includes(option))!
      .click();
    fixture.detectChanges();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    fixture.detectChanges();
  };

  it('only offers categories that fit the member, explaining why the others do not', async () => {
    await create();
    pick('Deporte', 'Hockey');
    // Intl separa el símbolo con un espacio no separable
    expect(el.textContent?.replace(/\s+/g, ' ')).toContain('Suma $ 15.000 al mes a la cuota');

    const options = open('Categoría').map((o) => ({
      text: o.textContent?.replace(/\s+/g, ' ').trim(),
      disabled: o.getAttribute('aria-disabled') === 'true',
    }));
    // Nombre y detalle van en spans separados, con una coma solo para lectores de pantalla
    expect(options).toEqual([
      { text: '1ra Femenina,16 años o más', disabled: false },
      { text: '1ra Masculina,Solo masculina', disabled: true },
      { text: 'Mini,No corresponde a su edad (20)', disabled: true },
    ]);
  });

  it('shows the chosen category with its ages apart in the closed select', async () => {
    await create();
    pick('Deporte', 'Hockey');
    pick('Categoría', '1ra Femenina');

    const trigger = el.querySelector('mat-select[aria-label="Categoría"] .mat-mdc-select-value');
    expect(trigger?.textContent?.replace(/\s+/g, ' ').trim()).toBe('1ra Femenina · 16 años o más');
  });

  it('does not offer sports where the member is already enrolled', async () => {
    await create({ excludedSportIds: ['hockey'] });
    expect(open('Deporte').map((o) => o.textContent?.trim())).toEqual(['Básquet']);
  });

  it('enrolls in the chosen category and closes with the membership', async () => {
    await create();
    const membership = { id: 'ms1' };
    save.mockReturnValue(of(membership));

    pick('Deporte', 'Hockey');
    pick('Categoría', '1ra Femenina');
    await submit();

    expect(save).toHaveBeenCalledWith('fem');
    expect(dialogRef.close).toHaveBeenCalledWith(membership);
  });

  it('keeps the sport fixed when changing category and shows API errors translated', async () => {
    await create({ change: { sportId: 'hockey', categoryId: 'fem' } });
    save.mockReturnValue(
      throwError(
        () => new HttpErrorResponse({ status: 400, error: { code: 'CategoryAgeMismatch' } }),
      ),
    );

    expect(el.querySelector('h2')?.textContent).toContain('Cambiar categoría');
    expect(
      el.querySelector('mat-select[aria-label="Deporte"]')?.getAttribute('aria-disabled'),
    ).toBe('true');
    await submit();

    expect(save).toHaveBeenCalledWith('fem');
    expect(el.querySelector('[role=alert]')?.textContent).toContain('no corresponde a la edad');
  });
});
