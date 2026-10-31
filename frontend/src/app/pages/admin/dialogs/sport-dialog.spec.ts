import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { SportsService } from '../../../services/sports.service';
import { Sport } from '../../../types/sport.type';
import { SportDialog, SportDialogData } from './sport-dialog';

const sport: Sport = { id: 's1', name: 'Hockey', isActive: true, currentFee: null, categories: [] };

describe('SportDialog', () => {
  let fixture: ComponentFixture<SportDialog>;
  let el: HTMLElement;
  let service: { createSport: ReturnType<typeof vi.fn>; updateSport: ReturnType<typeof vi.fn> };
  let close: ReturnType<typeof vi.fn>;

  async function render(data: SportDialogData = {}) {
    service = {
      createSport: vi.fn().mockReturnValue(of(sport)),
      updateSport: vi.fn().mockReturnValue(of(sport)),
    };
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [SportDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: { close } },
        { provide: SportsService, useValue: service },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(SportDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const type = async (value: string) => {
    const input = el.querySelector('input')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('creates a sport with the trimmed name', async () => {
    await render();
    expect(el.textContent).toContain('Nuevo deporte');
    await type('  Hockey ');

    await submit();

    expect(service.createSport).toHaveBeenCalledWith({ name: 'Hockey' });
    expect(close).toHaveBeenCalledWith(sport);
  });

  it('validates the name length', async () => {
    await render();

    await submit();
    expect(el.textContent).toContain('Introduce un nombre');

    await type('H');
    expect(el.textContent).toContain('Mínimo 2 caracteres');

    await type('x'.repeat(51));
    expect(el.textContent).toContain('Máximo 50 caracteres');
    expect(service.createSport).not.toHaveBeenCalled();
  });

  it('renames a sport', async () => {
    await render({ sport });
    expect(el.textContent).toContain('Renombrar deporte');
    expect(el.querySelector('input')!.value).toBe('Hockey');
    await type('Hockey sobre césped');

    await submit();

    expect(service.updateSport).toHaveBeenCalledWith('s1', { name: 'Hockey sobre césped' });
  });

  it('shows the API error and stays open', async () => {
    await render();
    service.createSport.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { status: 409, code: 'SportNameAlreadyExists' },
          }),
      ),
    );
    await type('Hockey');

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'Ya existe un deporte con ese nombre.',
    );
  });
});
