import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { BillingService } from '../../services/billing.service';
import { BillingStats as Stats } from '../../types/billing.type';
import { BillingStats } from './billing-stats';

const stats = (overrides: Partial<Stats> = {}): Stats => ({
  month: '2026-09',
  isGenerated: true,
  billed: 100000,
  collected: 60000,
  pendingThisMonth: 40000,
  overdueAmount: 22000,
  membershipsUpToDate: 8,
  membershipsWithDebt: 2,
  ...overrides,
});

async function render(response: Observable<Stats>) {
  await TestBed.configureTestingModule({
    imports: [BillingStats],
    providers: [
      provideRouter([]),
      { provide: BillingService, useValue: { getStats: () => response } },
    ],
  }).compileComponents();
  const fixture = TestBed.createComponent(BillingStats);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  return [...el.querySelectorAll('app-stat-card')].map((card) =>
    card.textContent!.replace(/\s+/g, ' ').trim(),
  );
}

describe('BillingStats', () => {
  it('shows the debt and the month collection', async () => {
    const cards = await render(of(stats()));

    expect(cards[0]).toContain('Deuda vencida');
    expect(cards[0]).toContain('$ 22.000');
    expect(cards[1]).toContain('Afiliaciones con deuda');
    expect(cards[1]).toContain('8 al día este mes');
    expect(cards[2]).toContain('Cobrado en septiembre');
    expect(cards[2]).toContain('De $ 100.000 facturado');
    expect(cards[3]).toContain('Falta cobrar de septiembre');
    expect(cards[3]).toContain('$ 40.000');
  });

  it('says when the month charges were not generated yet', async () => {
    const cards = await render(of(stats({ isGenerated: false })));

    expect(cards[2]).toContain('Las cuotas del mes todavía no se generaron');
  });

  it('shows the error in every card', async () => {
    const cards = await render(throwError(() => new HttpErrorResponse({ status: 500 })));

    expect(cards).toHaveLength(4);
    for (const card of cards) expect(card).toContain('—');
  });
});
