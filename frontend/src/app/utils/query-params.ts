/**
 * Valida un query param que debe ser uno de los valores permitidos (los enlaces del panel llevan a listados
 * ya filtrados). Cualquier otro valor, incluido `undefined`, se ignora.
 */
export function oneOf<T extends string>(
  value: string | undefined,
  allowed: readonly T[],
): T | null {
  return value !== undefined && (allowed as readonly string[]).includes(value)
    ? (value as T)
    : null;
}

/** Query param booleano: solo `"true"` activa el filtro. */
export function isTrue(value: string | undefined): boolean {
  return value === 'true';
}

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/** Query param con el Id de algo (p. ej. un plan): cualquier valor que no sea un Guid se ignora. */
export function guidOrNull(value: string | undefined): string | null {
  return value !== undefined && GUID.test(value) ? value.toLowerCase() : null;
}
