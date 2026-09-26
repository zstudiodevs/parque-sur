import { formatMoney, parseAmount } from './money';
import { describeAgeRange, parseAge } from './sports';

// Intl usa espacios no separables entre el símbolo y el número
const normalize = (text: string) => text.replace(/\s/g, ' ');

describe('money and sports utils', () => {
  it('formats amounts in pesos, with decimals only when needed', () => {
    expect(normalize(formatMoney(15000))).toBe('$ 15.000');
    expect(normalize(formatMoney(15000.5))).toBe('$ 15.000,50');
  });

  it('parses amounts in local and plain formats', () => {
    expect(parseAmount('15000')).toBe(15000);
    expect(parseAmount('15.000')).toBe(15000);
    expect(parseAmount('15.000,50')).toBe(15000.5);
    expect(parseAmount('$ 1.234.567,8')).toBe(1234567.8);
    expect(parseAmount('15000.5')).toBe(15000.5);
    expect(parseAmount('  ')).toBeNull();
    expect(parseAmount('abc')).toBeNaN();
    expect(parseAmount('-5')).toBeNaN();
  });

  it('parses ages', () => {
    expect(parseAge('')).toBeNull();
    expect(parseAge(' 12 ')).toBe(12);
    expect(parseAge('1.5')).toBeNaN();
  });

  it('describes age ranges', () => {
    expect(describeAgeRange(null, null)).toBe('Todas las edades');
    expect(describeAgeRange(null, 10)).toBe('Hasta 10 años');
    expect(describeAgeRange(30, null)).toBe('30 años o más');
    expect(describeAgeRange(13, 14)).toBe('De 13 a 14 años');
    expect(describeAgeRange(12, 12)).toBe('12 años');
  });
});
