import { maxLength, minLength, pattern, required, SchemaPathTree } from '@angular/forms/signals';
import { placeRule } from './safe-text';
import { USER_LIMITS as L } from './validation';

/** Número de calle: de 1 a 6 dígitos, o S/N (también "sn", "s / n"; el backend lo normaliza a "S/N"). */
export const STREET_NUMBER_PATTERN = /^(\d{1,6}|[sS]\s*\/?\s*[nN])$/;

/** Los campos de la dirección por partes, como están en los modelos del registro y del perfil. */
interface AddressPaths {
  street: SchemaPathTree<string>;
  streetNumber: SchemaPathTree<string>;
  unit: SchemaPathTree<string>;
  city: SchemaPathTree<string>;
}

/** Validaciones de la dirección (espejo de `User.SetStreet`/`SetStreetNumber`/`SetUnit`/`SetCity`). */
export function addressRules(path: AddressPaths): void {
  required(path.street, { message: 'Introduce la calle' });
  minLength(path.street, L.street.min, { message: `Mínimo ${L.street.min} caracteres` });
  maxLength(path.street, L.street.max, { message: `Máximo ${L.street.max} caracteres` });
  placeRule(path.street);

  required(path.streetNumber, { message: 'Introduce el número' });
  pattern(path.streetNumber, STREET_NUMBER_PATTERN, { message: 'Solo números, o S/N' });

  maxLength(path.unit, L.unit.max, { message: `Máximo ${L.unit.max} caracteres` });
  placeRule(path.unit);

  required(path.city, { message: 'Introduce tu ciudad' });
  minLength(path.city, L.city.min, { message: `Mínimo ${L.city.min} caracteres` });
  maxLength(path.city, L.city.max, { message: `Máximo ${L.city.max} caracteres` });
  placeRule(path.city);
}

/** El depto vacío viaja como `null` (sin departamento). */
export function toUnit(unit: string): string | null {
  const trimmed = unit.trim();
  return trimmed === '' ? null : trimmed;
}
