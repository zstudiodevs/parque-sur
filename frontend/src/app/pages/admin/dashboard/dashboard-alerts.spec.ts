import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Alerts } from '../../../types/membership.type';
import { toIsoDate } from '../../../utils/dates';
import { DashboardAlerts } from './dashboard-alerts';

const inDays = (days: number) => {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return toIsoDate(date);
};

const alerts: Alerts = {
  turningFifteen: [
    {
      memberId: 'm1',
      membershipId: 'ms1',
      firstName: 'Sol',
      lastName: 'Pérez',
      turnsFifteenOn: inDays(-3),
      holderName: 'Ana Pérez',
      holderEmail: 'ana@parquesur.test',
    },
    {
      memberId: 'm2',
      membershipId: 'ms2',
      firstName: 'Leo',
      lastName: 'Gómez',
      turnsFifteenOn: inDays(30),
      holderName: null,
      holderEmail: null,
    },
  ],
  turningFifteenTotal: 2,
  categoryYear: 2027,
  categoryMismatches: [
    {
      enrollmentId: 'e1',
      membershipId: 'ms3',
      memberId: 'm3',
      firstName: 'Tomás',
      lastName: 'Socio',
      sportName: 'Hockey',
      categoryName: 'Sub 14',
      minAge: 13,
      maxAge: 14,
      nextSportAge: 15,
    },
  ],
  categoryMismatchTotal: 25,
};

async function render(inputs: Record<string, unknown>) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(DashboardAlerts);
  for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const text = (el: Element | null | undefined) => el?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

describe('DashboardAlerts', () => {
  it('lists the minors turning 15, flagging the ones already overdue', async () => {
    const el = await render({ alerts });
    const [overdue, upcoming] = [...el.querySelectorAll('.panel')[0].querySelectorAll('li')];

    expect(overdue.querySelector('a')?.getAttribute('href')).toBe('/admin/memberships/ms1');
    expect(text(overdue)).toContain('Cumplió 15 el');
    expect(overdue.querySelector('.overdue')).not.toBeNull();
    expect(text(overdue)).toContain('Titular: Ana Pérez (ana@parquesur.test)');
    expect(text(upcoming)).toContain('Cumple 15 el');
    expect(upcoming.querySelector('.overdue')).toBeNull();
    expect(text(upcoming)).not.toContain('Titular');
  });

  it('lists the enrollments whose category no longer fits next year, with the rest counted', async () => {
    const el = await render({ alerts });
    const panel = el.querySelectorAll('.panel')[1];

    expect(text(panel.querySelector('h3'))).toBe('Categorías para 2027');
    expect(text(panel.querySelector('li'))).toContain('Hockey · Sub 14 (De 13 a 14 años)');
    expect(text(panel.querySelector('li'))).toContain('Edad deportiva en 2027: 15 años');
    expect(text(panel.querySelector('.more'))).toBe('y 24 más');
  });

  it('shows only the lists that have items, or the error', async () => {
    const onlyCategories = { ...alerts, turningFifteen: [], turningFifteenTotal: 0 };
    expect((await render({ alerts: onlyCategories })).querySelectorAll('.panel').length).toBe(1);

    TestBed.resetTestingModule();
    const el = await render({ alerts: null, error: 'Falló' });
    expect(text(el.querySelector('.message'))).toContain('Falló');
  });
});
