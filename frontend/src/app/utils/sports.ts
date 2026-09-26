/** Edad escrita por el usuario a número. `null` si está vacía, `NaN` si no es un entero. */
export function parseAge(text: string): number | null {
  const value = text.trim();
  if (value === '') return null;
  return /^\d+$/.test(value) ? Number(value) : NaN;
}

/** Rango de edad deportiva de una categoría en texto. */
export function describeAgeRange(minAge: number | null, maxAge: number | null): string {
  if (minAge === null && maxAge === null) return 'Todas las edades';
  if (minAge === null) return `Hasta ${maxAge} años`;
  if (maxAge === null) return `${minAge} años o más`;
  if (minAge === maxAge) return `${minAge} años`;
  return `De ${minAge} a ${maxAge} años`;
}
