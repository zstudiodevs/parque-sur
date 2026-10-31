import { formatMoney, parseAmount } from './money';

/** Intl usa espacios duros entre el signo y la cifra. */
const plain = (text: string) => text.replace(/\s/g, ' ');

describe('formatMoney', () => {
  it('shows pesos with thousands separators and no decimals for whole amounts', () => {
    expect(plain(formatMoney(15000))).toBe('$ 15.000');
    expect(plain(formatMoney(0))).toBe('$ 0');
  });

  it('shows decimals only when the amount has them', () => {
    expect(plain(formatMoney(15000.5))).toBe('$ 15.000,50');
  });
});

describe('parseAmount', () => {
  it('accepts plain and local formats', () => {
    expect(parseAmount('15000')).toBe(15000);
    expect(parseAmount('15000.5')).toBe(15000.5);
    expect(parseAmount('15.000')).toBe(15000);
    expect(parseAmount('15.000,50')).toBe(15000.5);
    expect(parseAmount('$ 15.000')).toBe(15000);
    expect(parseAmount(' 1.234.567 ')).toBe(1234567);
  });

  it('reads a dot with less than three decimals as the decimal separator', () => {
    expect(parseAmount('15.50')).toBe(15.5);
  });

  it('returns null when empty and NaN when it is not a number', () => {
    expect(parseAmount('')).toBeNull();
    expect(parseAmount('  $ ')).toBeNull();
    expect(parseAmount('abc')).toBeNaN();
    expect(parseAmount('-5')).toBeNaN();
    expect(parseAmount('1,2,3')).toBeNaN();
  });
});
