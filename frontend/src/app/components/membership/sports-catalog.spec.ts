import { TestBed } from '@angular/core/testing';
import { Sport } from '../../types/sport.type';
import { testSport } from './membership.testing';
import { SportsCatalog } from './sports-catalog';

describe('SportsCatalog', () => {
  async function render(sports: Sport[]) {
    const fixture = TestBed.createComponent(SportsCatalog);
    fixture.componentRef.setInput('sports', sports);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).textContent?.replace(/\s+/g, ' ') ?? '';
  }

  it('shows each active sport with its fee and its active categories', async () => {
    const text = await render([
      testSport(),
      testSport({ id: 's2', name: 'Fútbol', currentFee: null, categories: [] }),
      testSport({ id: 's3', name: 'Rugby', isActive: false }),
    ]);

    expect(text).toContain('Hockey');
    expect(text).toContain('+ $ 15.000 / mes');
    expect(text).toContain('PrimeraFemenina · 18 años o más');
    expect(text).toContain('Sub 10Mixta · Hasta 10 años');
    expect(text).not.toContain('Veteranas');
    expect(text).toContain('Fútbol');
    expect(text).toContain('Arancel a confirmar');
    expect(text).toContain('Sin categorías abiertas por ahora');
    expect(text).not.toContain('Rugby');
  });

  it('says when there are no sports yet', async () => {
    expect(await render([])).toContain('Todavía no hay deportes disponibles');
  });
});
