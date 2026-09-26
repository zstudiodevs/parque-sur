import { DATE_LOCALE } from './dates';

const MONEY_FORMAT = new Intl.NumberFormat(DATE_LOCALE, { style: 'currency', currency: 'ARS' });
const MONEY_FORMAT_INTEGER = new Intl.NumberFormat(DATE_LOCALE, {
  style: 'currency',
  currency: 'ARS',
  maximumFractionDigits: 0,
});

/** Monto en pesos: `$ 15.000` o `$ 15.000,50` (los decimales solo si los tiene). */
export function formatMoney(amount: number): string {
  return (Number.isInteger(amount) ? MONEY_FORMAT_INTEGER : MONEY_FORMAT).format(amount);
}

/**
 * Monto escrito por el usuario a número. Acepta `15000`, `15000.5`, `15.000`, `15.000,50` y `$ 15.000`.
 * Devuelve `null` si está vacío y `NaN` si no es un número.
 */
export function parseAmount(text: string): number | null {
  let value = text.replace(/[\s$]/g, '');
  if (value === '') return null;
  if (value.includes(',')) {
    // Formato local: el punto separa miles y la coma los decimales
    value = value.replace(/\./g, '').replace(',', '.');
  } else if (/^\d{1,3}(\.\d{3})+$/.test(value)) {
    // "15.000" son miles, no decimales
    value = value.replace(/\./g, '');
  }
  return /^\d+(\.\d+)?$/.test(value) ? Number(value) : NaN;
}
