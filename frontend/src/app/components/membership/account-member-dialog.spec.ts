import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { AccountMemberDialog } from './account-member-dialog';

describe('AccountMemberDialog', () => {
  let fixture: ComponentFixture<AccountMemberDialog>;
  let el: HTMLElement;
  let save: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    save = vi.fn().mockReturnValue(of({ id: 'ms1' }));
    close = vi.fn();
    await TestBed.configureTestingModule({
      imports: [AccountMemberDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { save } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(AccountMemberDialog);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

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

  it('adds the person by the email of their account', async () => {
    await type('hija@parquesur.test');

    await submit();

    expect(save).toHaveBeenCalledWith('hija@parquesur.test');
    expect(close).toHaveBeenCalledWith({ id: 'ms1' });
  });

  it('requires a valid email', async () => {
    await submit();
    expect(el.textContent).toContain('Introduce el email');

    await type('hija');
    expect(el.textContent).toContain('Introduce un email válido');
    expect(save).not.toHaveBeenCalled();
  });

  it('explains when there is no account with that email', async () => {
    save.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 404,
            error: { status: 404, code: 'MemberUserNotFound' },
          }),
      ),
    );
    await type('nadie@parquesur.test');

    await submit();

    expect(close).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain(
      'Esa persona tiene que registrarse primero.',
    );
  });
});
