/** Límites espejo de `UserConstants` del backend (Users.Domain/Constants/UserConstants.cs). */
export const USER_LIMITS = {
  firstName: { min: 3, max: 50 },
  lastName: { min: 3, max: 50 },
  address: { min: 5, max: 100 },
  city: { min: 3, max: 50 },
  email: { max: 255 },
  phoneNumber: { min: 5, max: 20 },
  password: { min: 8, max: 100 },
} as const;

/** Requisitos de contraseña por defecto de ASP.NET Identity, más la longitud mínima del backend. */
export const PASSWORD_RULES = [
  { id: 'length', label: `${USER_LIMITS.password.min}+ caracteres`, test: (v: string) => v.length >= USER_LIMITS.password.min },
  { id: 'upper', label: 'Una mayúscula', test: (v: string) => /[A-Z]/.test(v) },
  { id: 'lower', label: 'Una minúscula', test: (v: string) => /[a-z]/.test(v) },
  { id: 'digit', label: 'Un número', test: (v: string) => /[0-9]/.test(v) },
  { id: 'symbol', label: 'Un símbolo', test: (v: string) => /[^a-zA-Z0-9]/.test(v) },
] as const;
