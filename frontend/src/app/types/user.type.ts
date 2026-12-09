/** Espejo del enum `Gender` del backend (ParqueSur.Shared), serializado como string. */
export type Gender = 'Male' | 'Female';

export const GENDER_OPTIONS: readonly { value: Gender; label: string }[] = [
  { value: 'Female', label: 'Femenino' },
  { value: 'Male', label: 'Masculino' },
];

export interface User {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  /** Para mostrar: "Ciudad - Calle 123 - Dpto". */
  address: string;
  city: string;
  street: string;
  /** `null` en las cuentas anteriores a la dirección por partes: su dirección vieja quedó en `street`. */
  streetNumber: string | null;
  /** Piso y departamento, si tiene. */
  unit: string | null;
  /** Formato yyyy-MM-dd */
  birthDate: string;
  gender: Gender;
  phoneNumber: string;
  /** Cuándo aceptó recibir avisos por WhatsApp (instante UTC); `null` si no aceptó o lo retiró. */
  whatsAppConsentAt: string | null;
}

/**
 * Datos editables del perfil (`PUT /api/Users/me`): todo menos el Id, el email y el consentimiento de WhatsApp (que
 * tiene su propio endpoint).
 */
export type UpdateProfileRequest = Omit<
  User,
  'id' | 'email' | 'whatsAppConsentAt' | 'address' | 'streetNumber'
> & { streetNumber: string };
