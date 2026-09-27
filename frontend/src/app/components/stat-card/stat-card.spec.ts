import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { formatMoney } from '../../utils/money';
import { formatStat, StatCard } from './stat-card';

async function render(inputs: Record<string, unknown>) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(StatCard);
  for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

describe('formatStat', () => {
  it('groups thousands and abbreviates from 10.000', () => {
    expect(formatStat(0)).toBe('0');
    expect(formatStat(1284)).toBe('1.284');
    expect(formatStat(12_900)).toBe('12,9 mil');
    expect(formatStat(1_250_000)).toBe('1,3 M');
  });

  it('formats money in pesos, abbreviating only from the million', () => {
    expect(formatStat(245_000.4, 'money')).toBe(formatMoney(245_000));
    expect(formatStat(1_250_000, 'money')).toBe('$ 1,3 M');
  });

  it('formats hours as a duration', () => {
    expect(formatStat(0.4, 'hours')).toBe('Menos de 1 h');
    expect(formatStat(5.4, 'hours')).toBe('5 h');
    expect(formatStat(60, 'hours')).toBe('2,5 días');
  });
});

describe('StatCard', () => {
  it('shows the variation with an arrow and a tone that depends on which direction is good', async () => {
    const up = await render({
      label: 'Altas',
      value: 5,
      delta: { value: 3, label: 'vs agosto', goodWhen: 'up' },
    });
    expect(up.querySelector('.delta')?.classList).toContain('good');
    expect(up.querySelector('.delta')?.textContent).toContain('arrow_upward');
    expect(up.querySelector('.delta')?.textContent).toContain('+3 vs agosto');

    TestBed.resetTestingModule();
    const worse = await render({
      label: 'Bajas',
      value: 5,
      delta: { value: 2, label: 'vs agosto', goodWhen: 'down' },
    });
    expect(worse.querySelector('.delta')?.classList).toContain('bad');

    TestBed.resetTestingModule();
    const same = await render({
      label: 'Bajas',
      value: 0,
      delta: { value: 0, label: 'vs agosto', goodWhen: 'down' },
    });
    expect(same.querySelector('.delta')?.classList).toContain('neutral');
    expect(same.querySelector('.delta')?.textContent).toContain('Igual vs agosto');
  });

  it('shows the label, the value and the hint', async () => {
    const el = await render({
      label: 'Socios activos',
      value: 42,
      hint: 'En 10 afiliaciones activas',
    });
    expect(el.querySelector('.label')?.textContent).toContain('Socios activos');
    expect(el.querySelector('.value')?.textContent).toBe('42');
    expect(el.querySelector('.hint')?.textContent).toBe('En 10 afiliaciones activas');
    expect(el.querySelector('a')).toBeNull();
  });

  it('shows a skeleton while loading', async () => {
    const el = await render({ label: 'Socios activos', loading: true });
    expect(el.querySelector('.value')).toBeNull();
    expect(el.querySelector('.skeleton')).not.toBeNull();
    expect(el.querySelector('.card')?.getAttribute('aria-busy')).toBe('true');
  });

  it('shows a dash and the error instead of the hint', async () => {
    const el = await render({
      label: 'Socios activos',
      value: 3,
      hint: 'x',
      error: 'Sin conexión',
    });
    expect(el.querySelector('.value')?.textContent).toBe('—');
    expect(el.querySelector('.hint.error')?.textContent).toBe('Sin conexión');
  });

  it('turns the whole card into a link, with the list filters', async () => {
    const el = await render({
      label: 'Miembros pendientes',
      value: 1,
      link: '/admin/memberships',
      queryParams: { view: 'all', pendingMembers: 'true' },
    });
    expect(el.querySelector('a.card')?.getAttribute('href')).toBe(
      '/admin/memberships?view=all&pendingMembers=true',
    );
  });

  it('highlights the card with the attention tone', async () => {
    const el = await render({ label: 'Pendientes', value: 2, tone: 'attention' });
    expect(el.querySelector('.card')?.classList).toContain('attention');
  });
});
