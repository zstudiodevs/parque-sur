import { SchemaPath, validate } from '@angular/forms/signals';

/**
 * Espejo de `TextRules` del backend (Shared/Text), que es quien manda: acá solo se avisa antes de enviar. Lo que se
 * guarda puede salir en un email o un WhatsApp del club, así que no se aceptan HTML ni, en nombres y títulos, enlaces.
 */

/** Letras, espacios, apóstrofo, guion y punto (el backend unifica los apóstrofos y separa lo que sigue a un punto). */
const PERSON_NAME = /^[\p{L}\p{M}\s.'’´`‘ʼ-]*$/u;
const PLACE = /^[\p{L}\p{M}0-9\s.,;'’´`‘ʼ/°ºª()#&+-]*$/u;
const MARKUP = /<[A-Za-z/!?]/;
const LINK = /:\/\/|\bwww\.|[\p{L}\p{N}_-]{2}\.\p{L}{2}/iu;

export const isPersonName = (value: string): boolean => PERSON_NAME.test(value);
export const isPlace = (value: string): boolean => PLACE.test(value);
export const hasMarkup = (value: string): boolean => MARKUP.test(value);
export const hasLink = (value: string): boolean => LINK.test(value);

const MARKUP_ERROR = { kind: 'markup', message: 'No uses etiquetas HTML' };

/** Nombre o apellido. */
export function personNameRule(path: SchemaPath<string>): void {
  validate(path, ({ value }) =>
    isPersonName(value()) ? undefined : { kind: 'personName', message: 'Usa solo letras' },
  );
}

/** Calle, ciudad o departamento. */
export function placeRule(path: SchemaPath<string>): void {
  validate(path, ({ value }) =>
    isPlace(value())
      ? undefined
      : { kind: 'place', message: 'Usa solo letras, números y puntuación' },
  );
}

/** Título corto (deporte, categoría, plan, rival, evento): sin HTML ni enlaces. */
export function labelRule(path: SchemaPath<string>): void {
  validate(path, ({ value }) => {
    if (hasMarkup(value())) return MARKUP_ERROR;
    return hasLink(value())
      ? { kind: 'link', message: 'Sin enlaces: deja un espacio después del punto' }
      : undefined;
  });
}

/** Texto libre (motivos, notas, lugares, descripciones): sin HTML; admite enlaces. */
export function freeTextRule(path: SchemaPath<string>): void {
  validate(path, ({ value }) => (hasMarkup(value()) ? MARKUP_ERROR : undefined));
}
