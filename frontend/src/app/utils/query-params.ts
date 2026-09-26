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
