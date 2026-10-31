import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Fee } from '../../../types/fee.type';
import { startOfToday, toIsoDate } from '../../../utils/dates';
import { FeeSection } from './fee-section';

/** Fecha `yyyy-MM-dd` a `days` días de hoy. */
const day = (days: number) => {
  const date = startOfToday();
  date.setDate(date.getDate() + days);
  return toIsoDate(date);
};

const scheduled: Fee = { id: 'f3', amount: 20000, validFrom: day(30) };
const current: Fee = { id: 'f2', amount: 15000, validFrom: day(-30) };
const past: Fee = { id: 'f1', amount: 12000, validFrom: day(-400) };

describe('FeeSection', () => {
  let fixture: ComponentFixture<FeeSection>;
  let el: HTMLElement;

  async function render(currentFee: Fee | null, fees: Fee[]) {
    await TestBed.configureTestingModule({ imports: [FeeSection] }).compileComponents();
    fixture = TestBed.createComponent(FeeSection);
    fixture.componentRef.setInput('heading', 'Cuota mensual');
    fixture.componentRef.setInput('addLabel', 'Nueva cuota');
    fixture.componentRef.setInput('noneLabel', 'Sin cuota');
    fixture.componentRef.setInput('emptyHint', 'Carga la cuota social de este plan.');
    fixture.componentRef.setInput('currentFee', currentFee);
    fixture.componentRef.setInput('fees', fees);
    el = fixture.nativeElement;
    await fixture.whenStable();
  }

  const text = (selector: string) =>
    [...el.querySelectorAll(selector)].map((e) => e.textContent?.replace(/\s+/g, ' ').trim());

  it('highlights the current fee and labels the history', async () => {
    await render(current, [scheduled, current, past]);

    expect(text('.current-fee')[0]).toContain('$ 15.000');
    expect(text('.fee-status .badge')).toEqual(['Programado', 'Vigente', 'Anterior']);
    expect(el.querySelectorAll('li.past')).toHaveLength(1);
  });

  it('only lets remove scheduled fees', async () => {
    await render(current, [scheduled, current, past]);
    const removed = vi.fn();
    fixture.componentInstance.remove.subscribe(removed);

    const buttons = el.querySelectorAll<HTMLButtonElement>(
      '[aria-label="Quitar monto programado"]',
    );
    expect(buttons).toHaveLength(1);
    buttons[0].click();

    expect(removed).toHaveBeenCalledWith(expect.objectContaining({ id: 'f3' }));
  });

  it('without a current fee, says when the first one starts', async () => {
    await render(null, [scheduled]);

    expect(text('.current-fee')[0]).toContain('Sin cuota');
    expect(text('.current-fee')[0]).toContain('El primero rige desde el');
  });

  it('without any fee, shows the hint and no history', async () => {
    await render(null, []);

    expect(text('.current-fee')[0]).toContain('Carga la cuota social de este plan.');
    expect(el.querySelector('.fee-list')).toBeNull();
  });

  it('emits add', async () => {
    await render(null, []);
    const added = vi.fn();
    fixture.componentInstance.add.subscribe(added);

    el.querySelector<HTMLButtonElement>('.section-header button')!.click();

    expect(added).toHaveBeenCalled();
  });
});
