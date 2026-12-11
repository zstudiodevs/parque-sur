import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { account } from '../../../components/billing/billing.testing';
import { EnrollDialogData } from '../../../components/membership/enroll-dialog';
import { MemberList } from '../../../components/membership/member-list';
import { BillingService } from '../../../services/billing.service';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { MembershipsService } from '../../../services/memberships.service';
import { Enrollment, Member, Membership } from '../../../types/membership.type';
import { ChangePlanDialog } from '../dialogs/change-plan-dialog';
import { RejectDialogData } from '../dialogs/reject-dialog';
import { MembershipDetail } from './membership-detail';

const hockey: Enrollment = {
  id: 'e1',
  memberId: 'm2',
  sportId: 's1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Sub 14',
  categoryGender: 'Female',
  status: 'Pending',
  requestedAt: '2026-09-01T00:00:00Z',
  reviewedAt: null,
  rejectionReason: null,
  endedAt: null,
  isBonified: false,
};

const member = (overrides: Partial<Member>): Member => ({
  id: 'm1',
  userId: 'u1',
  memberNumber: 120,
  status: 'Active',
  isHolder: true,
  firstName: 'Ana',
  lastName: 'Pérez',
  email: 'ana@parquesur.test',
  birthDate: '1990-01-01',
  gender: 'Female',
  joinedAt: '2026-01-01T00:00:00Z',
  enrollments: [],
  ...overrides,
});

const lucia = member({
  id: 'm2',
  userId: null,
  memberNumber: null,
  isHolder: false,
  firstName: 'Lucía',
  email: null,
  birthDate: '2013-01-01',
  enrollments: [hockey],
});

const membership = (overrides: Partial<Membership> = {}): Membership => ({
  id: 'ms1',
  status: 'Active',
  plan: { id: 'fam', name: 'Familia', kind: 'Family', isBonified: false },
  currentFee: { id: 'f1', amount: 35000, validFrom: '2026-01-01' },
  requestedAt: '2026-01-01T10:00:00Z',
  reviewedAt: '2026-01-02T10:00:00Z',
  rejectionReason: null,
  members: [member({}), lucia],
  sportFees: [],
  monthlyTotal: 35000,
  ...overrides,
});

describe('MembershipDetail', () => {
  let fixture: ComponentFixture<MembershipDetail>;
  let el: HTMLElement;
  let memberships: Record<
    | 'get'
    | 'reject'
    | 'suspend'
    | 'reactivate'
    | 'cancel'
    | 'addMemberWithAccount'
    | 'addMinor'
    | 'approveMember'
    | 'rejectMember'
    | 'removeMember',
    ReturnType<typeof vi.fn>
  >;
  let enrollments: Record<
    'enroll' | 'approve' | 'reject' | 'changeCategory' | 'end' | 'bonify' | 'unbonify',
    ReturnType<typeof vi.fn>
  >;
  let dialog: { open: ReturnType<typeof vi.fn> };
  let snackBar: { open: ReturnType<typeof vi.fn> };

  const dialogsReturn = (...results: unknown[]) => {
    for (const result of results) {
      dialog.open.mockReturnValueOnce({ afterClosed: () => of(result) });
    }
  };
  const button = (label: string) =>
    [...el.querySelectorAll<HTMLButtonElement>('.header-actions button')].find((b) =>
      b.textContent?.includes(label),
    );
  const memberList = () =>
    fixture.debugElement.query(By.directive(MemberList)).componentInstance as MemberList;
  const updated = membership({ monthlyTotal: 50000 });

  async function render(current = membership()) {
    const respond = () => vi.fn().mockReturnValue(of(updated));
    memberships = {
      get: vi.fn().mockReturnValue(of(current)),
      reject: respond(),
      suspend: respond(),
      reactivate: respond(),
      cancel: respond(),
      addMemberWithAccount: respond(),
      addMinor: respond(),
      approveMember: respond(),
      rejectMember: respond(),
      removeMember: respond(),
    };
    enrollments = {
      enroll: respond(),
      approve: respond(),
      reject: respond(),
      changeCategory: respond(),
      end: respond(),
      bonify: respond(),
      unbonify: respond(),
    };
    dialog = { open: vi.fn() };
    snackBar = { open: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [MembershipDetail],
      providers: [
        provideRouter([]),
        { provide: MembershipsService, useValue: memberships },
        { provide: EnrollmentsService, useValue: enrollments },
        { provide: BillingService, useValue: { getAccount: () => of(account()) } },
        { provide: MatDialog, useValue: dialog },
        { provide: MatSnackBar, useValue: snackBar },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(MembershipDetail);
    fixture.componentRef.setInput('id', 'ms1');
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const shows = (message: string) =>
    expect(snackBar.open).toHaveBeenCalledWith(message, undefined, { duration: 3000 });

  it('shows the holder, the plan, the fee and the account', async () => {
    await render();

    expect(memberships.get).toHaveBeenCalledWith('ms1');
    expect(el.querySelector('h1')?.textContent).toBe('Ana Pérez');
    expect(el.querySelector('.title .badge')?.textContent).toBe('Activa');
    const facts = el.querySelector('.facts')!.textContent!.replace(/\s+/g, ' ');
    expect(facts).toContain('Familia · Grupo familiar');
    expect(facts).toContain('$ 35.000');
    expect(facts).toContain('N.º 120');
    expect(facts).toContain('Aprobada');
    expect(el.querySelector('app-membership-account')).not.toBeNull();
  });

  it('shows the rejection reason and no account for a rejected request', async () => {
    await render(membership({ status: 'Rejected', rejectionReason: 'Faltan datos' }));

    expect(el.querySelector('[role=status]')?.textContent).toContain('«Faltan datos»');
    expect(el.querySelector('app-membership-account')).toBeNull();
    expect(el.querySelectorAll('.header-actions button')).toHaveLength(0);
  });

  it('approves a pending request', async () => {
    await render(membership({ status: 'Pending', reviewedAt: null }));
    dialogsReturn(updated);

    button('Aprobar')!.click();
    await fixture.whenStable();

    expect(dialog.open.mock.calls[0][1]).toEqual({
      data: { membership: membership({ status: 'Pending', reviewedAt: null }) },
    });
    shows('Afiliación aprobada');
  });

  it('rejects a pending request with a reason', async () => {
    await render(membership({ status: 'Pending', reviewedAt: null }));
    dialogsReturn(updated);

    button('Rechazar')!.click();
    await fixture.whenStable();

    const data = dialog.open.mock.calls[0][1].data as RejectDialogData<Membership>;
    data.save('Faltan datos');
    expect(memberships.reject).toHaveBeenCalledWith('ms1', 'Faltan datos');
    shows('Solicitud rechazada');
  });

  it('suspends and cancels after confirming', async () => {
    await render();
    dialogsReturn(true, true);

    button('Suspender')!.click();
    await fixture.whenStable();
    expect(memberships.suspend).toHaveBeenCalledWith('ms1');
    shows('Afiliación suspendida');

    button('Cancelar')!.click();
    await fixture.whenStable();
    expect(dialog.open.mock.calls[1][1].data.confirmLabel).toBe('Cancelar afiliación');
    expect(memberships.cancel).toHaveBeenCalledWith('ms1');
  });

  it('does nothing when the confirmation is cancelled', async () => {
    await render();
    dialogsReturn(false);

    button('Suspender')!.click();
    await fixture.whenStable();

    expect(memberships.suspend).not.toHaveBeenCalled();
    expect(snackBar.open).not.toHaveBeenCalled();
  });

  it('reactivates a suspended membership without asking', async () => {
    await render(membership({ status: 'Suspended' }));

    button('Reactivar')!.click();
    await fixture.whenStable();

    expect(dialog.open).not.toHaveBeenCalled();
    expect(memberships.reactivate).toHaveBeenCalledWith('ms1');
    shows('Afiliación reactivada');
  });

  it('adds members only to a pending or active family group', async () => {
    await render(
      membership({
        plan: { id: 'ind', name: 'Individual', kind: 'Individual', isBonified: false },
      }),
    );
    expect(el.textContent).not.toContain('Sumar');

    TestBed.resetTestingModule();
    await render();
    dialogsReturn(updated, updated);
    [...el.querySelectorAll<HTMLButtonElement>('.section-header button')]
      .find((b) => b.textContent?.includes('Sumar'))!
      .click();
    await fixture.whenStable();
    const items = [...document.querySelectorAll<HTMLButtonElement>('button[mat-menu-item]')];

    items[0].click();
    await fixture.whenStable();
    dialog.open.mock.calls[0][1].data.save('hija@parquesur.test');
    expect(memberships.addMemberWithAccount).toHaveBeenCalledWith('ms1', 'hija@parquesur.test');

    items[1].click();
    await fixture.whenStable();
    const minor = {
      firstName: 'Sol',
      lastName: 'Pérez',
      birthDate: '2020-01-01',
      gender: 'Female' as const,
    };
    dialog.open.mock.calls[1][1].data.save(minor);
    expect(memberships.addMinor).toHaveBeenCalledWith('ms1', minor);
    shows('Miembro sumado');
  });

  it('approves, rejects and removes members', async () => {
    await render();
    dialogsReturn(true, true);

    memberList().approve.emit(lucia);
    expect(memberships.approveMember).toHaveBeenCalledWith('ms1', 'm2');
    shows('Lucía aprobado');

    memberList().reject.emit(lucia);
    expect(memberships.rejectMember).toHaveBeenCalledWith('ms1', 'm2');

    memberList().remove.emit(lucia);
    expect(dialog.open.mock.calls[1][1].data.title).toBe('¿Quitar a Lucía del grupo?');
    expect(memberships.removeMember).toHaveBeenCalledWith('ms1', 'm2');
    shows('Lucía ya no está en el grupo');
  });

  it('enrolls a member excluding the sports they already play', async () => {
    await render();
    dialogsReturn(updated);

    memberList().enroll.emit(lucia);

    const data = dialog.open.mock.calls[0][1].data as EnrollDialogData;
    expect(data.excludedSportIds).toEqual(['s1']);
    data.save('c9');
    expect(enrollments.enroll).toHaveBeenCalledWith('ms1', 'm2', 'c9');
    shows('Lucía inscripto');
  });

  it('manages the enrollments', async () => {
    await render();
    const action = { member: lucia, enrollment: hockey };

    memberList().approveEnrollment.emit(action);
    expect(enrollments.approve).toHaveBeenCalledWith('ms1', 'e1');
    shows('Lucía inscripto en Hockey');

    dialogsReturn(updated);
    memberList().rejectEnrollment.emit(action);
    dialog.open.mock.calls[0][1].data.save('Sin cupo');
    expect(enrollments.reject).toHaveBeenCalledWith('ms1', 'e1', 'Sin cupo');

    dialogsReturn(updated);
    memberList().changeCategory.emit(action);
    const change = dialog.open.mock.calls[1][1].data as EnrollDialogData;
    expect(change.change).toEqual({ sportId: 's1', categoryId: 'c1' });
    change.save('c2');
    expect(enrollments.changeCategory).toHaveBeenCalledWith('ms1', 'e1', 'c2');
    shows('Categoría cambiada');

    dialogsReturn(true);
    memberList().endEnrollment.emit(action);
    expect(enrollments.end).toHaveBeenCalledWith('ms1', 'e1');
    shows('Baja registrada');
  });

  it('bonifies a fee and removes the bonification after confirming', async () => {
    await render();
    const action = { member: lucia, enrollment: hockey };

    dialogsReturn(true);
    memberList().bonifyEnrollment.emit(action);
    expect(dialog.open.mock.calls[0][1].data).toEqual(
      expect.objectContaining({ title: '¿Bonificar Hockey de Lucía?', confirmLabel: 'Bonificar' }),
    );
    expect(dialog.open.mock.calls[0][1].data.message).toContain('anúlalas y vuelve a generarlas');
    expect(dialog.open.mock.calls[0][1].data.message).toContain(
      'la cuota social se sigue cobrando',
    );
    expect(enrollments.bonify).toHaveBeenCalledWith('ms1', 'e1');
    shows('Arancel de Hockey bonificado');

    dialogsReturn(true);
    memberList().unbonifyEnrollment.emit(action);
    expect(dialog.open.mock.calls[1][1].data.confirmLabel).toBe('Quitar bonificación');
    expect(enrollments.unbonify).toHaveBeenCalledWith('ms1', 'e1');
    shows('Hockey vuelve a cobrarse');

    dialogsReturn(false);
    memberList().bonifyEnrollment.emit(action);
    expect(enrollments.bonify).toHaveBeenCalledTimes(1);

    // Con el plan bonificado, la cuota social tampoco se cobra
    TestBed.resetTestingModule();
    await render(
      membership({ plan: { id: 'sec', name: 'Secretaría', kind: 'Family', isBonified: true } }),
    );
    dialogsReturn(false);
    memberList().bonifyEnrollment.emit(action);
    expect(dialog.open.mock.calls[0][1].data.message).not.toContain('cuota social');
  });

  it('changes the plan of an active or suspended membership', async () => {
    const bonified = membership({
      plan: { id: 'sec', name: 'Secretaría', kind: 'Family', isBonified: true },
      monthlyTotal: 0,
    });
    await render();
    dialogsReturn(bonified);

    button('Cambiar plan')!.click();
    await fixture.whenStable();

    expect(dialog.open).toHaveBeenCalledWith(ChangePlanDialog, {
      data: { membership: membership() },
    });
    shows('Plan cambiado a Secretaría');
    // El plan bonificado se marca y el desglose muestra la cuota social bonificada
    const facts = el.querySelector('.facts')!.textContent!.replace(/\s+/g, ' ');
    expect(facts).toContain('Secretaría · Grupo familiar Bonificado');
    expect(el.querySelector('app-fee-breakdown')?.textContent).toContain('Bonificada');

    TestBed.resetTestingModule();
    await render(membership({ status: 'Suspended' }));
    expect(button('Cambiar plan')).toBeDefined();
    TestBed.resetTestingModule();
    await render(membership({ status: 'Pending', reviewedAt: null }));
    expect(button('Cambiar plan')).toBeUndefined();
  });

  it('shows the updated membership after an action', async () => {
    await render();

    memberList().approve.emit(lucia);
    await fixture.whenStable();

    expect(el.querySelector('.facts')?.textContent?.replace(/\s/g, ' ')).toContain('$ 50.000');
  });

  it('shows action errors', async () => {
    await render();
    memberships.approveMember.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { status: 400 } })),
    );

    memberList().approve.emit(lucia);

    expect(snackBar.open).toHaveBeenCalledWith(expect.any(String), 'Cerrar', { duration: 6000 });
  });

  it('shows when the membership does not exist', async () => {
    await TestBed.configureTestingModule({
      imports: [MembershipDetail],
      providers: [
        provideRouter([]),
        {
          provide: MembershipsService,
          useValue: { get: () => throwError(() => new HttpErrorResponse({ status: 404 })) },
        },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(MembershipDetail);
    fixture.componentRef.setInput('id', 'nope');
    el = fixture.nativeElement;
    await fixture.whenStable();

    expect(el.querySelector('[role=alert]')).not.toBeNull();
    expect(el.querySelector('a.eyebrow')?.getAttribute('href')).toBe('/admin/memberships');
  });
});
