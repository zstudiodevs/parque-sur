import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { startOfToday, toIsoDate } from '../../../utils/dates';
import { CommitteeDialog, CommitteeDialogData } from './committee-dialog';

const assignment = { id: 'a1' };

describe('CommitteeDialog', () => {
  let fixture: ComponentFixture<CommitteeDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  async function render(data: Partial<CommitteeDialogData> = {}) {
    save = vi.fn().mockReturnValue(of(assignment));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [CommitteeDialog],
      providers: [
        {
          provide: MAT_DIALOG_DATA,
          useValue: { sportId: 's1', sportName: 'Hockey', save, ...data },
        },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(CommitteeDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const type = async (input: HTMLInputElement, value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const email = () => el.querySelector<HTMLInputElement>('input[type=email]')!;
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  it('adds the member to the sport committee from today', async () => {
    await render();
    expect(el.textContent).toContain('todas las categorías de Hockey');
    await type(email(), ' comision@parquesur.test ');

    await submit();

    expect(save).toHaveBeenCalledWith({
      email: 'comision@parquesur.test',
      sportId: 's1',
      from: toIsoDate(startOfToday()),
    });
    expect(close).toHaveBeenCalledWith(assignment);
  });

  it('lets choose the start date', async () => {
    await render();
    await type(email(), 'comision@parquesur.test');
    await type(
      el.querySelector<HTMLInputElement>('input[placeholder="dd/mm/aaaa"]')!,
      '01/03/2027',
    );

    await submit();

    expect(save).toHaveBeenCalledWith(expect.objectContaining({ from: '2027-03-01' }));
  });

  it('requires a valid email', async () => {
    await render();

    await submit();
    expect(el.textContent).toContain('Introduce el email');

    await type(email(), 'comision');
    expect(el.textContent).toContain('Introduce un email válido');
    expect(save).not.toHaveBeenCalled();
  });

  it('shows the API error and stays open', async () => {
    await render({
      save: vi.fn().mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 409,
              error: { status: 409, code: 'CommitteeAlreadyAssigned' },
            }),
        ),
      ),
    });
    await type(email(), 'comision@parquesur.test');

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain('ya integra la subcomisión');
  });
});
