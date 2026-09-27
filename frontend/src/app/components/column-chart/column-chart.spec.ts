import { TestBed } from '@angular/core/testing';
import { ColumnChart, ColumnItem } from './column-chart';

async function render(inputs: Record<string, unknown>) {
  const fixture = TestBed.createComponent(ColumnChart);
  for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const items: ColumnItem[] = [
  { id: '2026-07', label: 'jul', value: 2 },
  { id: '2026-08', label: 'ago', value: 0 },
  { id: '2026-09', label: 'sept', value: 4, title: 'septiembre 2026: 4 altas' },
];

describe('ColumnChart', () => {
  it('draws each column proportional to the largest, highlighting the last one', async () => {
    const el = await render({ items, ariaLabel: 'Altas por mes' });
    const columns = [...el.querySelectorAll('li')];

    expect(columns.map((c) => (c.querySelector('.bar') as HTMLElement).style.height)).toEqual([
      '50%',
      '0%',
      '100%',
    ]);
    expect(columns.map((c) => c.querySelector('.value')?.textContent)).toEqual(['2', '0', '4']);
    expect(columns.map((c) => c.classList.contains('current'))).toEqual([false, false, true]);
    expect(el.querySelector('ul')?.getAttribute('aria-label')).toBe('Altas por mes');
  });

  it('uses the given tooltip or builds one', async () => {
    const el = await render({ items });
    const columns = [...el.querySelectorAll('li')];

    expect(columns[0].getAttribute('title')).toBe('jul: 2');
    expect(columns[2].getAttribute('title')).toBe('septiembre 2026: 4 altas');
  });

  it('shows skeleton columns while loading and the error when it fails', async () => {
    const loading = await render({ items: [], loading: true });
    expect(loading.querySelectorAll('.bar.skeleton').length).toBe(6);

    TestBed.resetTestingModule();
    const failed = await render({ items, error: 'Falló' });
    expect(failed.querySelector('ul')).toBeNull();
    expect(failed.querySelector('.message')?.textContent).toContain('Falló');
  });
});
