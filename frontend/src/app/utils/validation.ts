/** Límites espejo de `UserConstants` del backend (Users.Domain/Constants/UserConstants.cs). */
export const USER_LIMITS = {
  firstName: { min: 3, max: 50 },
  lastName: { min: 3, max: 50 },
  street: { min: 3, max: 100 },
  /** De 1 a 6 dígitos, o S/N. */
  streetNumber: { max: 6 },
  unit: { max: 20 },
  city: { min: 3, max: 50 },
  email: { max: 255 },
  phoneNumber: { min: 5, max: 20 },
  password: { min: 8, max: 100 },
} as const;

/** Límites espejo de `SportConstants`, `CategoryConstants` y `SportFeeConstants` (Sports.Domain/Constants). */
export const SPORT_LIMITS = {
  sportName: { min: 2, max: 50 },
  categoryName: { min: 2, max: 50 },
  age: { min: 0, max: 99 },
  feeDecimals: 2,
} as const;

/** Edad deportiva máxima (inclusive) de una categoría mixta: a partir de ahí se separan por género. */
export const MIXED_CATEGORY_MAX_AGE = 10;

/**
 * Límites espejo de Members.Domain/Constants (`PlanConstants`, `MembershipConstants`, `MemberConstants`).
 * Los nombres de los menores usan los mismos límites que los de los usuarios.
 */
export const MEMBERSHIP_LIMITS = {
  planName: { min: 2, max: 50 },
  planDescription: { max: 250 },
  rejectionReason: { max: 500 },
  /** Los menores sin cuenta deben tener menos de esta edad al darse de alta. */
  dependentMaxAge: 15,
  /** Edad mínima del titular de un plan familiar. */
  familyHolderMinAge: 18,
} as const;

/**
 * Email con el dominio completo ("juana@parquesur.com.ar"): el validador `email` de Angular acepta "juana@parquesur".
 * Espejo de la regla de `User.SetEmail` (Users.Domain). Solo para emails nuevos (registro): buscar cuentas que ya
 * existen sigue aceptando cualquier email que el backend haya guardado.
 */
export const EMAIL_WITH_DOMAIN = /^[^\s@]+@([^\s@.]+\.)+\p{L}{2,}$/u;

/**
 * Requisitos de la contraseña, espejo de `ClubPasswordValidator` (Users.Persistence) y del largo mínimo del backend.
 * Cualquier letra (ñ, á, ü…) es letra, con su mayúscula y su minúscula; símbolo es lo que no es letra ni número.
 */
export const PASSWORD_RULES = [
  {
    id: 'length',
    label: `${USER_LIMITS.password.min}+ caracteres`,
    test: (v: string) => v.length >= USER_LIMITS.password.min,
  },
  { id: 'upper', label: 'Una mayúscula', test: (v: string) => /\p{Lu}/u.test(v) },
  { id: 'lower', label: 'Una minúscula', test: (v: string) => /\p{Ll}/u.test(v) },
  { id: 'digit', label: 'Un número', test: (v: string) => /[0-9]/.test(v) },
  { id: 'symbol', label: 'Un símbolo', test: (v: string) => /[^\p{L}\p{Nd}]/u.test(v) },
] as const;

/** Espejo de `MatchConstants` (Schedule.Domain). */
export const MATCH_LIMITS = {
  opponentMin: 2,
  opponentMax: 100,
  locationMax: 200,
  notesMax: 1000,
  callupNoteMax: 200,
} as const;

/** Espejo de `TrainingConstants` (Schedule.Domain). */
export const TRAINING_LIMITS = {
  locationMax: 200,
  cancelReasonMax: 200,
} as const;

/** Espejo de `BillingConstants` (Billing.Domain). */
export const BILLING_LIMITS = {
  amountDecimals: 2,
  noteMax: 200,
  voidReasonMax: 200,
} as const;

/** Espejo de `SportEventConstants` (Schedule.Domain). */
export const SPORT_EVENT_LIMITS = {
  titleMin: 2,
  titleMax: 100,
  descriptionMax: 1000,
  locationMax: 200,
} as const;
