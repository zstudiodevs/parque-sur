import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { debtor } from '../../../components/billing/billing.testing';
import { BillingService } from '../../../services/billing.service';
import { Debtor } from '../../../types/billing.type';
import { DebtorsList } from './debtors-list';

async function render(items: Debtor[], minOverdue?: string) {
  const searchDebtors = vi
    .fn()
    .mockReturnValue(of({ items, total: items.length, page: 1, pageSize: 20 }));
  await TestBed.configureTestingModule({
    imports: [DebtorsList],
    providers: [
      provideRouter([]),
      { provide: BillingService, useValue: { searchDebtors, getStats: () => of(null) } },
    ],
  }).compileComponents();
  const fixture = TestBed.createComponent(DebtorsList);
  if (minOverdue) fixture.componentRef.setInput('minOverdue', minOverdue);
  await fixture.whenStable();
  return { fixture, el: fixture.nativeElement as HTMLElement, searchDebtors };
}

describe('DebtorsList', () => {
  afterEach(() => vi.restoreAllMocks());

  it('applies the minimum of overdue charges from the query params', async () => {
    const { searchDebtors } = await render([], '2');

    expect(searchDebtors).toHaveBeenCalledWith(expect.objectContaining({ minOverdue: 2 }));
  });

  it('opens WhatsApp with the reminder already written', async () => {
    const open = vi.spyOn(window, 'open').mockReturnValue(null);
    const { el } = await render([debtor()]);

    const button = el.querySelector<HTMLButtonElement>('button.notify');
    expect(button?.getAttribute('aria-label')).toBe('Avisar por WhatsApp a Juana Pérez');
    button!.click();

    expect(open).toHaveBeenCalledOnce();
    const [url, target] = open.mock.calls[0];
    expect(target).toBe('_blank');
    const link = new URL(String(url));
    expect(link.origin + link.pathname).toBe('https://wa.me/5491123456789');
    expect(link.searchParams.get('text')).toContain('Hola, Juana.');
    expect(link.searchParams.get('text')).toContain('julio $ 11.500, agosto $ 10.500');
  });

  it('cannot remind a holder without a phone', async () => {
    const open = vi.spyOn(window, 'open').mockReturnValue(null);
    const { el } = await render([debtor({ holderPhoneNumber: null })]);

    const button = el.querySelector<HTMLButtonElement>('.notify button');
    expect(button?.disabled).toBe(true);
    expect(button?.getAttribute('aria-label')).toContain('no tiene teléfono cargado');
    button!.click();
    expect(open).not.toHaveBeenCalled();
  });
});
