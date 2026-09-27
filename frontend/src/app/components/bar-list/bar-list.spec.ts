import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { BarItem, BarList } from './bar-list';

async function render(inputs: Record<string, unknown>) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(BarList);
  for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const items: BarItem[] = [
  {
    id: 'a',
    label: 'Hockey',
    value: 200,
    valueLabel: '$ 200',
    detail: '2 × $ 100',
    link: ['/x', 'a'],
  },
  { id: 'b', label: 'Básquet', value: 50 },
  { id: 'c', label: 'Tenis', value: 0 },
];

describe('BarList', () => {
  it('draws each bar proportional to the largest, keeping the order', async () => {
    const el = await render({ items, ariaLabel: 'Por deporte' });
    const rows = [...el.querySelectorAll('li')];

    expect(rows.map((r) => r.querySelector('.label')?.textContent)).toEqual([
      'Hockey',
      'Básquet',
      'Tenis',
    ]);
    const widths = rows.map((r) => (r.querySelector('.bar') as HTMLElement).style.width);
    expect(widths).toEqual(['100%', '25%', '0%']);
    expect(el.querySelector('ul')?.getAttribute('aria-label')).toBe('Por deporte');
  });

  it('labels each bar with its value and detail, and links when asked', async () => {
    const el = await render({ items });
    const [first, second] = [...el.querySelectorAll('li')];

    expect(first.querySelector('.value')?.textContent).toBe('$ 200');
    expect(first.querySelector('.detail')?.textContent).toBe('2 × $ 100');
    expect(first.querySelector('a.label')?.getAttribute('href')).toBe('/x/a');
    expect(second.querySelector('.value')?.textContent).toBe('50');
    expect(second.querySelector('a')).toBeNull();
  });

  it('shows the empty text, the loading rows or the error', async () => {
    expect((await render({ items: [], emptyText: 'Nada' })).textContent).toContain('Nada');
    TestBed.resetTestingModule();
    expect((await render({ items: [], loading: true })).querySelectorAll('.skeleton').length).toBe(
      6,
    );
    TestBed.resetTestingModule();
    expect(
      (await render({ items, error: 'Falló' })).querySelector('.error')?.textContent,
    ).toContain('Falló');
  });
});
