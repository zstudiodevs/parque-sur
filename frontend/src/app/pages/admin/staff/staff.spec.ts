import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Observable, of, throwError } from 'rxjs';
import { StaffService } from '../../../services/staff.service';
import { AuthStore } from '../../../stores/auth.store';
import { StaffMember } from '../../../types/staff.type';
import { User } from '../../../types/user.type';
import { Staff } from './staff';

const staff: StaffMember[] = [
  {
    userId: 'me',
    firstName: 'Ana',
    lastName: 'Admin',
    email: 'ana@parquesur.test',
    roles: ['Admin', 'Secretary'],
  },
  {
    userId: 'u2',
    firstName: 'Sofía',
    lastName: 'Gómez',
    email: 'sofia@parquesur.test',
    roles: ['Secretary'],
  },
];

describe('Staff', () => {
  let fixture: ComponentFixture<Staff>;
  let el: HTMLElement;
  let staffService: {
    getStaff: ReturnType<typeof vi.fn>;
    assign: ReturnType<typeof vi.fn>;
    remove: ReturnType<typeof vi.fn>;
  };
  let dialog: { open: ReturnType<typeof vi.fn> };
  let snackBar: { open: ReturnType<typeof vi.fn> };

  async function render(response: Observable<StaffMember[]> = of(staff)) {
    staffService = {
      getStaff: vi.fn().mockReturnValue(response),
      assign: vi.fn(),
      remove: vi.fn().mockReturnValue(of(undefined)),
    };
    dialog = { open: vi.fn() };
    snackBar = { open: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [Staff],
      providers: [
        { provide: StaffService, useValue: staffService },
        { provide: MatDialog, useValue: dialog },
        { provide: MatSnackBar, useValue: snackBar },
      ],
    }).compileComponents();
    TestBed.inject(AuthStore).setUser({ id: 'me' } as User);
    fixture = TestBed.createComponent(Staff);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  afterEach(() => TestBed.inject(AuthStore).clear());

  const rows = () =>
    [...el.querySelectorAll('.people li')].map((li) => li.textContent?.replace(/\s+/g, ' '));
  const removeButtons = () =>
    [...el.querySelectorAll<HTMLButtonElement>('.people button')].map((b) =>
      b.getAttribute('aria-label'),
    );

  it('lists the staff with their roles and explains each role', async () => {
    await render();

    expect(el.querySelector('.legend')?.textContent).toContain('Secretaría');
    expect(rows()[0]).toContain('Ana Admin');
    expect(rows()[0]).toContain('Administrador');
    expect(rows()[1]).toContain('sofia@parquesur.test');
    expect(rows()[1]).toContain('Secretaría');
  });

  it('does not offer to remove your own Admin role', async () => {
    await render();

    expect(removeButtons()).toEqual([
      'Quitar el rol Secretaría a Ana Admin',
      'Quitar el rol Secretaría a Sofía Gómez',
    ]);
  });

  it('removes a role after confirming and reloads', async () => {
    await render();
    dialog.open.mockReturnValue({ afterClosed: () => of(true) });

    el.querySelectorAll<HTMLButtonElement>('.people button')[1].click();
    await fixture.whenStable();

    expect(staffService.remove).toHaveBeenCalledWith('u2', 'Secretary');
    expect(staffService.getStaff).toHaveBeenCalledTimes(2);
    expect(snackBar.open).toHaveBeenCalledWith('Rol quitado', undefined, { duration: 3000 });
  });

  it('does nothing if the removal is cancelled', async () => {
    await render();
    dialog.open.mockReturnValue({ afterClosed: () => of(false) });

    el.querySelectorAll<HTMLButtonElement>('.people button')[1].click();
    await fixture.whenStable();

    expect(staffService.remove).not.toHaveBeenCalled();
  });

  it('adds someone through the dialog and reloads', async () => {
    await render();
    dialog.open.mockReturnValue({ afterClosed: () => of(staff[1]) });

    el.querySelector<HTMLButtonElement>('.header-actions button')!.click();
    await fixture.whenStable();

    const data = dialog.open.mock.calls[0][1].data;
    data.save({ email: 'sofia@parquesur.test', role: 'Secretary' });
    expect(staffService.assign).toHaveBeenCalledWith({
      email: 'sofia@parquesur.test',
      role: 'Secretary',
    });
    expect(staffService.getStaff).toHaveBeenCalledTimes(2);
    expect(snackBar.open.mock.calls[0][0]).toContain('Sofía Gómez ya es parte del personal');
  });

  it('shows the error when the list fails', async () => {
    await render(throwError(() => new HttpErrorResponse({ status: 500 })));

    expect(el.querySelector('[role=alert]')).not.toBeNull();
  });
});
