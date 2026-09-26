import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { SportsService } from '../../../services/sports.service';
import { Sport } from '../../../types/sport.type';
import { SportsList } from './sports-list';

const sports: Sport[] = [
  {
    id: 's1',
    name: 'Hockey',
    isActive: true,
    currentFee: { id: 'f1', amount: 15000, validFrom: '2026-01-01' },
    categories: [
      { id: 'c1', name: '1ra A', gender: 'Female', minAge: null, maxAge: null, isActive: true },
      { id: 'c2', name: '1ra B', gender: 'Female', minAge: null, maxAge: null, isActive: false },
    ],
  },
  { id: 's2', name: 'Básquet', isActive: false, currentFee: null, categories: [] },
];

describe('SportsList', () => {
  let fixture: ComponentFixture<SportsList>;
  let el: HTMLElement;
  let sportsService: { getSports: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    sportsService = { getSports: vi.fn().mockReturnValue(of(sports)) };
    await TestBed.configureTestingModule({
      imports: [SportsList],
      providers: [provideRouter([]), { provide: SportsService, useValue: sportsService }],
    }).compileComponents();

    fixture = TestBed.createComponent(SportsList);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  it('shows each sport with its active categories and current fee', () => {
    const cards = [...el.querySelectorAll('.card')].map((c) => c.textContent?.replace(/\s+/g, ' '));
    const values = [...el.querySelectorAll('.card')[0].querySelectorAll('dd')].map((dd) =>
      dd.textContent?.replace(/\s+/g, ' ').trim(),
    );

    expect(cards[0]).toContain('Hockey');
    expect(values).toEqual(['1', '$ 15.000']);
    expect(cards[1]).toContain('Inactivo');
    expect(cards[1]).toContain('Sin arancel');
    expect(el.querySelector('.card')?.getAttribute('href')).toBe('/s1');
  });

  it('reloads including inactive sports when the toggle is on', async () => {
    expect(sportsService.getSports).toHaveBeenLastCalledWith(false);

    el.querySelector<HTMLButtonElement>('mat-slide-toggle button')!.click();
    await fixture.whenStable();

    expect(sportsService.getSports).toHaveBeenLastCalledWith(true);
  });
});
