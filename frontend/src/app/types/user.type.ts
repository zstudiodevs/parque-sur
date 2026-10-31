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
  address: string;
  city: string;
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
export type UpdateProfileRequest = Omit<User, 'id' | 'email' | 'whatsAppConsentAt'>;
