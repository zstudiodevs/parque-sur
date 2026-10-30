export interface PhoneCountry {
  /** ISO 3166-1 alfa-2 */
  code: string;
  name: string;
  /** Prefijo internacional sin '+' */
  dialCode: string;
  /** Dígito que se antepone al número nacional en los móviles (Argentina: 9). */
  mobilePrefix?: string;
  /** Longitud exacta de código de área + número (sin 0 ni 15), si el país la fija. */
  nationalLength?: number;
  /** El código de área es obligatorio. */
  areaRequired: boolean;
}

export const DEFAULT_PHONE_COUNTRY = 'AR';

export const PHONE_COUNTRIES: readonly PhoneCountry[] = [
  {
    code: 'AR',
    name: 'Argentina',
    dialCode: '54',
    mobilePrefix: '9',
    nationalLength: 10,
    areaRequired: true,
  },
  { code: 'BO', name: 'Bolivia', dialCode: '591', areaRequired: false },
  { code: 'BR', name: 'Brasil', dialCode: '55', nationalLength: 11, areaRequired: true },
  { code: 'CL', name: 'Chile', dialCode: '56', areaRequired: false },
  { code: 'CO', name: 'Colombia', dialCode: '57', areaRequired: false },
  { code: 'EC', name: 'Ecuador', dialCode: '593', areaRequired: false },
  { code: 'ES', name: 'España', dialCode: '34', areaRequired: false },
  { code: 'US', name: 'Estados Unidos', dialCode: '1', nationalLength: 10, areaRequired: true },
  { code: 'MX', name: 'México', dialCode: '52', nationalLength: 10, areaRequired: true },
  { code: 'PY', name: 'Paraguay', dialCode: '595', areaRequired: false },
  { code: 'PE', name: 'Perú', dialCode: '51', areaRequired: false },
  { code: 'UY', name: 'Uruguay', dialCode: '598', areaRequired: false },
  { code: 'VE', name: 'Venezuela', dialCode: '58', areaRequired: false },
];

/** Límites genéricos (E.164 admite hasta 15 dígitos incluyendo el prefijo del país). */
export const PHONE_AREA_MAX = 5;
export const PHONE_NATIONAL_MIN = 6;
export const PHONE_NATIONAL_MAX = 12;

export function findPhoneCountry(code: string): PhoneCountry | undefined {
  return PHONE_COUNTRIES.find((c) => c.code === code);
}

/** Compone el número en formato internacional (E.164): +54 9 11 23456789 → "+5491123456789". */
export function composePhoneNumber(countryCode: string, area: string, number: string): string {
  const country = findPhoneCountry(countryCode);
  if (!country) throw new Error(`Unknown phone country: ${countryCode}`);
  return `+${country.dialCode}${country.mobilePrefix ?? ''}${digits(area)}${digits(number)}`;
}

/**
 * Valida código de área + número para el país elegido. Devuelve el error de cada campo
 * (en español) o null. Pensado para Argentina: área sin 0 y número sin 15.
 * Los mensajes son cortos a propósito: los campos de área y número son estrechos en móvil.
 */
export function validatePhoneParts(
  countryCode: string,
  area: string,
  number: string,
): { area?: string; number?: string } | null {
  const country = findPhoneCountry(countryCode);
  if (!country) return null;

  const a = digits(area);
  const n = digits(number);
  if (!n) return null; // "requerido" lo resuelve el validador required

  if (area.trim() && a !== area.trim()) return { area: 'Solo números' };
  if (a.startsWith('0')) return { area: 'Sin el 0' };
  if (country.areaRequired && !a) return { area: 'Requerido' };
  if (a.length > PHONE_AREA_MAX) return { area: `Máx. ${PHONE_AREA_MAX}` };

  if (n !== number.trim()) return { number: 'Solo números' };

  const national = a + n;
  const expected = country.nationalLength;
  if (country.mobilePrefix && expected && n.startsWith('15') && national.length === expected + 2) {
    return { number: 'Quita el 15' };
  }
  if (expected && national.length !== expected) {
    const diff = Math.abs(expected - national.length);
    const verb = national.length < expected ? 'Falta' : 'Sobra';
    return { number: diff === 1 ? `${verb} 1 dígito` : `${verb}n ${diff} dígitos` };
  }
  if (national.length < PHONE_NATIONAL_MIN) return { number: 'Muy corto' };
  if (national.length > PHONE_NATIONAL_MAX) return { number: 'Muy largo' };
  return null;
}

function digits(value: string): string {
  return value.replace(/\D/g, '');
}

export interface PhoneParts {
  country: string;
  area: string;
  number: string;
}

/**
 * Descompone un número E.164 guardado por la API en país, área y número para precargar un formulario.
 * El largo del código de área no se puede deducir sin una tabla por país, así que se estima; como
 * `composePhoneNumber` solo concatena los dígitos, cualquier reparto vuelve a dar el mismo número.
 * Si el prefijo no es de ningún país conocido, devuelve el país por defecto con todos los dígitos en el número.
 */
export function splitPhoneNumber(e164: string): PhoneParts {
  const all = digits(e164);
  const country = [...PHONE_COUNTRIES]
    .sort((a, b) => b.dialCode.length - a.dialCode.length)
    .find((c) => all.startsWith(c.dialCode));
  if (!country) return { country: DEFAULT_PHONE_COUNTRY, area: '', number: all };

  let national = all.slice(country.dialCode.length);
  if (country.mobilePrefix && national.startsWith(country.mobilePrefix)) {
    national = national.slice(country.mobilePrefix.length);
  }

  const areaLength = country.areaRequired ? guessAreaLength(country.code, national) : 0;
  return {
    country: country.code,
    area: national.slice(0, areaLength),
    number: national.slice(areaLength),
  };
}

/** Largo de área más probable: los de las grandes ciudades (AMBA, CDMX…) son más cortos. */
function guessAreaLength(countryCode: string, national: string): number {
  switch (countryCode) {
    case 'AR':
      return national.startsWith('11') ? 2 : 3;
    case 'MX':
      return /^(55|33|81)/.test(national) ? 2 : 3;
    case 'BR':
      return 2;
    default:
      return 3;
  }
}

/**
 * Número E.164 para mostrar: "+5491123456789" → "+54 9 11 2345-6789". Con un prefijo desconocido lo devuelve tal cual.
 */
export function formatPhoneNumber(e164: string): string {
  const all = digits(e164);
  const parts = splitPhoneNumber(e164);
  const country = findPhoneCountry(parts.country);
  if (!country || !all.startsWith(country.dialCode)) return e164;

  const national = all.slice(country.dialCode.length);
  const mobile =
    country.mobilePrefix && national.startsWith(country.mobilePrefix)
      ? ` ${country.mobilePrefix}`
      : '';
  const area = parts.area ? ` ${parts.area}` : '';
  const number =
    parts.number.length > 4
      ? `${parts.number.slice(0, -4)}-${parts.number.slice(-4)}`
      : parts.number;
  return `+${country.dialCode}${mobile}${area} ${number}`;
}

/**
 * Enlace para escribirle por WhatsApp (wa.me usa el número internacional sin '+'); con `text`, el mensaje queda
 * escrito y solo falta tocar enviar.
 */
export function whatsAppUrl(e164: string, text?: string): string {
  const url = `https://wa.me/${digits(e164)}`;
  return text ? `${url}?text=${encodeURIComponent(text)}` : url;
}
